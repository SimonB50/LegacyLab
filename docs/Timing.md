# Scheduler (Timing)

`LegacyLab.API.Features.Timing` runs code later on the game's main thread: after a delay, periodically, in the next frame, or as a coroutine. It behaves identically on every supported game version (`v5`–`v13`, including the .NET 3.5 builds) and does not require plugins to reference `UnityEngine`.

For in-game verification see [In-Game Testing](Testing.md#10-scheduler-timing).

---

## Quick Reference

| Method | Runs | Returns |
| :--- | :--- | :--- |
| `Timing.CallDelayed(float delay, Action action, bool cancelOnRoundRestart = true)` | Once, after `delay` seconds (`0` = next frame). | `ScheduledTask` |
| `Timing.CallPeriodically(float interval, Action action, bool cancelOnRoundRestart = true)` | Every `interval` seconds (first run after one interval) until cancelled. | `ScheduledTask` |
| `Timing.NextFrame(Action action, bool cancelOnRoundRestart = true)` | Once, in the next frame. | `ScheduledTask` |
| `Timing.RunCoroutine(IEnumerator<float> coroutine, bool cancelOnRoundRestart = true)` | A coroutine; each `yield return` is the number of seconds to wait (`0` = next frame). | `ScheduledTask` |
| `Timing.RunOnMainThread(Action action)` | Once, in the next frame, on the main thread. For code on other threads (web requests, file I/O). Never cancelled by round restarts. | `ScheduledTask` |
| `Timing.CancelOwnedBy(Plugin plugin)` | Cancels every task of a plugin (done automatically when it is disabled). | — |
| `Timing.Now` | The scheduler clock in seconds (real time, survives scene reloads). | `float` |
| `Timing.ActiveCount` | Number of tasks that will still run. | `int` |

`ScheduledTask` exposes `IsRunning`, `CancelOnRoundRestart`, and `Cancel()` (safe to call from any thread, repeatedly, or from inside the task itself).

---

## Examples

```csharp
using System.Collections.Generic;
using System.Threading;
using LegacyLab.API.Features;
using LegacyLab.API.Features.Wrappers;

// Once, 5 seconds from now.
Timing.CallDelayed(5f, () => Server.Broadcast("Five seconds later!", 3));

// Every second until cancelled.
ScheduledTask scoreboard = Timing.CallPeriodically(1f, UpdateScoreboard);
// ... later:
scoreboard.Cancel();

// Coroutine: plain C# iterator, no UnityEngine reference needed.
Timing.RunCoroutine(Countdown(10));

IEnumerator<float> Countdown(int seconds)
{
    for (int i = seconds; i > 0; i--)
    {
        Server.Broadcast($"Starting in {i}...", 1);
        yield return 1f;   // wait one second
    }

    Server.Broadcast("Go!", 3);
}

// From a background thread back to the game.
ThreadPool.QueueUserWorkItem(_ =>
{
    string motd = DownloadMotd();                   // slow, off the main thread
    Timing.RunOnMainThread(() => Server.Broadcast(motd, 10));
});
```

---

## Behaviour

| Topic | Behaviour |
| :--- | :--- |
| **Thread safety** | Every method may be called from any thread. Callbacks always run on the main thread, at the earliest in the next frame (also for `CallDelayed(0, ...)`). |
| **Round restart** | Tasks scheduled with `cancelOnRoundRestart: true` (the default) are cancelled when the round restarts, right before `RoundEvents.Restarting` fires — so tasks scheduled *inside* `Restarting` handlers survive. Pass `false` for tasks that must outlive the round. |
| **Plugin disable** | All tasks scheduled by a plugin (detected from the callback's assembly) are cancelled after its `OnDisabled()`. |
| **Exceptions** | An exception in a callback is logged with the owning plugin's name as the prefix. Delayed and periodic tasks keep their schedule; a coroutine that throws is stopped (its state is no longer reliable). |
| **Periodic drift** | After a hitch, missed runs of a periodic task are skipped instead of being fired in a burst. |
| **Performance** | One `Update` loop drives all tasks; nothing is allocated per frame while no task is due. |

> [!NOTE]
> Scheduling is not the right tool for per-frame network hooks. For work that must happen on every movement packet or transmit tick, use the dedicated events (`SyncingPosition`, `TransmittingPosition`) instead.
