using System;
using System.Collections.Generic;
using System.Threading;

using LegacyLab.API.Events.Patches.RemoteAdmin;
using LegacyLab.API.Features;
using LegacyLab.API.Features.Commands;

using Player = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.ExamplePlugin;

public partial class ExamplePlugin
{
    private static readonly List<ScheduledTask> TimingTestTasks = new();

    /// <summary>
    /// Tests <see cref="Timing"/>:
    /// <c>TIMING delay [sec]</c>, <c>repeat [interval] [count]</c>, <c>countdown [n]</c>, <c>thread</c>, <c>throw</c>,
    /// <c>restart</c>, <c>status</c>, <c>cancel</c>.
    /// </summary>
    /// <param name="context">The command context.</param>
    [Command("TIMING", CommandType.RemoteAdmin, Description = "Tests the Timing scheduler.", Usage = "delay/repeat/countdown/thread/throw/restart/status/cancel [args]")]
    private void OnTimingCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

        string[] args = ctx.Arguments ?? new string[0];
        string sub = args.Length > 1 ? args[1].ToLowerInvariant() : "status";
        Player sender = ctx.Sender;

        switch (sub)
        {
            case "delay":
            {
                float seconds = ParseFloat(args, 2, 3f);
                float scheduledAt = Timing.Now;
                Track(Timing.CallDelayed(seconds, () =>
                    Notify(sender, $"[TIMING] Delayed task ran after {Timing.Now - scheduledAt:0.00}s (asked for {seconds:0.00}s).")));
                ctx.Reply($"[TIMING] Scheduled a delayed task in {seconds:0.00}s.", true);
                break;
            }

            case "repeat":
            {
                float interval = ParseFloat(args, 2, 1f);
                int count = (int)ParseFloat(args, 3, 5f);
                int runs = 0;
                ScheduledTask task = null;
                task = Timing.CallPeriodically(interval, () =>
                {
                    runs++;
                    Notify(sender, $"[TIMING] Periodic run {runs}/{count}.");
                    if (runs >= count)
                        task.Cancel();
                });
                Track(task);
                ctx.Reply($"[TIMING] Running a periodic task every {interval:0.00}s, {count} times.", true);
                break;
            }

            case "countdown":
            {
                int from = (int)ParseFloat(args, 2, 5f);
                Track(Timing.RunCoroutine(Countdown(sender, from)));
                ctx.Reply($"[TIMING] Started a coroutine counting down from {from}.", true);
                break;
            }

            case "thread":
            {
                int mainThread = Thread.CurrentThread.ManagedThreadId;
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    int workerThread = Thread.CurrentThread.ManagedThreadId;
                    Timing.RunOnMainThread(() =>
                        Notify(sender, $"[TIMING] Scheduled from thread {workerThread}, ran on thread {Thread.CurrentThread.ManagedThreadId} (main = {mainThread})."));
                });
                ctx.Reply("[TIMING] Queued work on a background thread that schedules back to the main thread.", true);
                break;
            }

            case "throw":
            {
                Track(Timing.CallDelayed(1f, () => throw new InvalidOperationException("Intentional test exception (TIMING throw, delayed).")));
                int runs = 0;
                ScheduledTask periodic = null;
                periodic = Timing.CallPeriodically(1f, () =>
                {
                    runs++;
                    Notify(sender, $"[TIMING] Periodic run {runs}/3 (throws on run 2, must keep going).");
                    if (runs >= 3)
                        periodic.Cancel();
                    if (runs == 2)
                        throw new InvalidOperationException("Intentional test exception (TIMING throw, periodic).");
                });
                Track(periodic);
                ctx.Reply("[TIMING] Scheduled a throwing delayed task and a periodic task that throws once.", true);
                break;
            }

            case "restart":
            {
                Track(Timing.CallDelayed(60f, () => Notify(sender, "[TIMING] ERROR: the default task survived a round restart.")));
                Track(Timing.CallDelayed(60f, () => Notify(sender, "[TIMING] OK: the cancelOnRoundRestart = false task survived the restart."), cancelOnRoundRestart: false));
                ctx.Reply("[TIMING] Scheduled two tasks in 60s. Restart the round now: only the 'OK' one must run.", true);
                break;
            }

            case "cancel":
            {
                int cancelled = 0;
                foreach (ScheduledTask task in TimingTestTasks)
                {
                    if (task.IsRunning)
                        cancelled++;
                    task.Cancel();
                }

                TimingTestTasks.Clear();
                ctx.Reply($"[TIMING] Cancelled {cancelled} running test task(s).", true);
                break;
            }

            default:
                TimingTestTasks.RemoveAll(task => !task.IsRunning);
                ctx.Reply(
                    $"[TIMING] Active tasks (all plugins): {Timing.ActiveCount}, started by this command: {TimingTestTasks.Count}.\n" +
                    "Usage: TIMING <delay [sec]|repeat [interval] [count]|countdown [n]|thread|throw|restart|status|cancel>",
                    true);
                break;
        }
    }

    private static IEnumerator<float> Countdown(Player sender, int from)
    {
        for (int i = from; i > 0; i--)
        {
            Notify(sender, $"[TIMING] Countdown: {i}");
            yield return 1f;
        }

        Notify(sender, "[TIMING] Countdown finished.");
    }

    private static void Track(ScheduledTask task) => TimingTestTasks.Add(task);

    private static void Notify(Player player, string message)
    {
        ConsoleLogger.Info(message, "ExamplePlugin");
        player?.Broadcast(message, 3);
    }

    private static float ParseFloat(string[] args, int index, float fallback) =>
        args.Length > index && float.TryParse(args[index], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float value)
            ? value
            : fallback;
}
