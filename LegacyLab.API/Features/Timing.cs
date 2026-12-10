using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;

using LegacyLab.API.Loader.Plugin;

using UnityEngine;

namespace LegacyLab.API.Features;

/// <summary>
/// Runs code later on the game's main thread: after a delay, periodically, in the next frame, or as a coroutine.
/// Works the same on every game version.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>All methods are thread-safe; callbacks always run on the main thread, at the earliest in the next frame.</item>
/// <item>Tasks scheduled with <c>cancelOnRoundRestart</c> (the default) are cancelled when the round restarts.</item>
/// <item>Tasks are cancelled when the plugin that scheduled them is disabled.</item>
/// <item>An exception in a callback is logged with the plugin's name. Delayed and periodic tasks keep their schedule;
/// a coroutine that throws is stopped.</item>
/// </list>
/// <example>
/// <code>
/// Timing.CallDelayed(5f, () => Server.Broadcast("5 seconds later", 3));
/// ScheduledTask task = Timing.CallPeriodically(1f, UpdateScoreboard);
/// task.Cancel();
///
/// Timing.RunCoroutine(Countdown());
/// IEnumerator&lt;float&gt; Countdown()
/// {
///     for (int i = 3; i &gt; 0; i--)
///     {
///         Server.Broadcast(i.ToString(), 1);
///         yield return 1f; // seconds to wait; 0 = next frame
///     }
/// }
/// </code>
/// </example>
/// </remarks>
public static class Timing
{
    private static readonly List<ScheduledTask> Tasks = new();

    private static readonly List<ScheduledTask> Pending = new();

    private static readonly Predicate<ScheduledTask> IsFinished = task => !task.IsRunning;

    private static int _mainThreadId = -1;

    private static int _pendingCount;

    /// <summary>
    /// Gets the clock used by the scheduler, in seconds (real time, unaffected by time scale and scene reloads).
    /// </summary>
    public static float Now => Time.realtimeSinceStartup;

    /// <summary>
    /// Gets the number of scheduled tasks that have not finished or been cancelled.
    /// </summary>
    public static int ActiveCount
    {
        get
        {
            lock (Pending)
            {
                int count = 0;
                foreach (ScheduledTask task in Tasks)
                {
                    if (task.IsRunning)
                        count++;
                }

                foreach (ScheduledTask task in Pending)
                {
                    if (task.IsRunning)
                        count++;
                }

                return count;
            }
        }
    }

    /// <summary>
    /// Runs <paramref name="action"/> once after <paramref name="delay"/> seconds.
    /// </summary>
    /// <param name="delay">Seconds to wait (0 = next frame).</param>
    /// <param name="action">The code to run.</param>
    /// <param name="cancelOnRoundRestart">Whether a round restart cancels the task.</param>
    /// <returns>The task, which can be cancelled.</returns>
    public static ScheduledTask CallDelayed(float delay, Action action, bool cancelOnRoundRestart = true)
    {
        if (action == null)
            throw new ArgumentNullException(nameof(action));

        return Schedule(new ScheduledTask(ScheduledTask.TaskKind.Delayed, action, null, Math.Max(0f, delay), 0f, cancelOnRoundRestart, action.Method.DeclaringType?.Assembly));
    }

    /// <summary>
    /// Runs <paramref name="action"/> every <paramref name="interval"/> seconds (first run after one interval) until the
    /// task is cancelled.
    /// </summary>
    /// <param name="interval">Seconds between runs (at least one frame).</param>
    /// <param name="action">The code to run.</param>
    /// <param name="cancelOnRoundRestart">Whether a round restart cancels the task.</param>
    /// <returns>The task, which must be cancelled to stop it.</returns>
    public static ScheduledTask CallPeriodically(float interval, Action action, bool cancelOnRoundRestart = true)
    {
        if (action == null)
            throw new ArgumentNullException(nameof(action));

        float safeInterval = Math.Max(0f, interval);
        return Schedule(new ScheduledTask(ScheduledTask.TaskKind.Periodic, action, null, safeInterval, safeInterval, cancelOnRoundRestart, action.Method.DeclaringType?.Assembly));
    }

    /// <summary>
    /// Runs <paramref name="action"/> once in the next frame.
    /// </summary>
    /// <param name="action">The code to run.</param>
    /// <param name="cancelOnRoundRestart">Whether a round restart cancels the task.</param>
    /// <returns>The task, which can be cancelled.</returns>
    public static ScheduledTask NextFrame(Action action, bool cancelOnRoundRestart = true) =>
        CallDelayed(0f, action, cancelOnRoundRestart);

    /// <summary>
    /// Runs a coroutine. Each <c>yield return</c> value is the number of seconds to wait before resuming
    /// (<c>0</c> = next frame); <c>yield break</c> or the end of the method finishes it.
    /// </summary>
    /// <param name="coroutine">The coroutine, e.g. the result of a method returning <c>IEnumerator&lt;float&gt;</c>.</param>
    /// <param name="cancelOnRoundRestart">Whether a round restart cancels the task.</param>
    /// <returns>The task, which can be cancelled.</returns>
    public static ScheduledTask RunCoroutine(IEnumerator<float> coroutine, bool cancelOnRoundRestart = true)
    {
        if (coroutine == null)
            throw new ArgumentNullException(nameof(coroutine));

        return Schedule(new ScheduledTask(ScheduledTask.TaskKind.Coroutine, null, coroutine, 0f, 0f, cancelOnRoundRestart, coroutine.GetType().Assembly));
    }

    /// <summary>
    /// Runs <paramref name="action"/> on the main thread in the next frame. Meant for code running on other threads
    /// (e.g. web requests) that needs to touch the game. Not cancelled by round restarts.
    /// </summary>
    /// <param name="action">The code to run.</param>
    /// <returns>The task, which can be cancelled.</returns>
    public static ScheduledTask RunOnMainThread(Action action) => CallDelayed(0f, action, false);

    /// <summary>
    /// Cancels every task scheduled by <paramref name="plugin"/>. Called automatically when a plugin is disabled.
    /// </summary>
    /// <param name="plugin">The plugin.</param>
    public static void CancelOwnedBy(Plugin plugin)
    {
        if (plugin == null)
            return;

        lock (Pending)
        {
            CancelWhere(Tasks, task => task.OwnerPlugin == plugin);
            CancelWhere(Pending, task => task.OwnerPlugin == plugin);
        }
    }

    /// <summary>
    /// Gets a value indicating whether the calling thread is the game's main thread (also <see langword="true"/> before
    /// the loader initialised timing, when the thread is not known yet).
    /// </summary>
    internal static bool IsMainThread => _mainThreadId == -1 || Thread.CurrentThread.ManagedThreadId == _mainThreadId;

    /// <summary>
    /// Creates the update loop. Called by the loader on the main thread before plugins are enabled.
    /// </summary>
    internal static void Initialize()
    {
        _mainThreadId = Thread.CurrentThread.ManagedThreadId;
        TimingDriver.Ensure();
    }

    /// <summary>
    /// Cancels the tasks scheduled with <c>cancelOnRoundRestart</c>. Called when the round restarts.
    /// </summary>
    internal static void OnRoundRestart()
    {
        lock (Pending)
        {
            CancelWhere(Tasks, task => task.CancelOnRoundRestart);
            CancelWhere(Pending, task => task.CancelOnRoundRestart);
        }
    }

    /// <summary>
    /// Runs the due tasks. Called once per frame by <see cref="TimingDriver"/>.
    /// </summary>
    internal static void Tick()
    {
        if (_pendingCount > 0)
        {
            lock (Pending)
            {
                Tasks.AddRange(Pending);
                Pending.Clear();
                _pendingCount = 0;
            }
        }

        if (Tasks.Count == 0)
            return;

        float now = Now;
        bool anyFinished = false;
        for (int i = 0; i < Tasks.Count; i++)
        {
            ScheduledTask task = Tasks[i];
            if (task.IsRunning && now >= task.NextRun)
                task.Run(now);

            anyFinished |= !task.IsRunning;
        }

        if (anyFinished)
        {
            // Structural changes happen under the lock so ActiveCount can be read from any thread.
            lock (Pending)
                Tasks.RemoveAll(IsFinished);
        }
    }

    private static ScheduledTask Schedule(ScheduledTask task)
    {
        task.NextRun = Now + task.Delay;

        lock (Pending)
        {
            Pending.Add(task);
            _pendingCount = Pending.Count;
        }

        // Creating the update object must happen on the main thread.
        if (Thread.CurrentThread.ManagedThreadId == _mainThreadId)
            TimingDriver.Ensure();

        return task;
    }

    private static void CancelWhere(List<ScheduledTask> tasks, Predicate<ScheduledTask> match)
    {
        foreach (ScheduledTask task in tasks)
        {
            if (match(task))
                task.Cancel();
        }
    }
}

/// <summary>
/// A task scheduled with <see cref="Timing"/>.
/// </summary>
public sealed class ScheduledTask
{
    private readonly Action _action;

    private readonly IEnumerator<float> _coroutine;

    private readonly float _interval;

    private readonly Assembly _ownerAssembly;

    private Plugin _ownerPlugin;

    private bool _ownerResolved;

    private volatile bool _isRunning = true;

    internal ScheduledTask(TaskKind kind, Action action, IEnumerator<float> coroutine, float delay, float interval, bool cancelOnRoundRestart, Assembly ownerAssembly)
    {
        Kind = kind;
        _action = action;
        _coroutine = coroutine;
        Delay = delay;
        _interval = interval;
        CancelOnRoundRestart = cancelOnRoundRestart;
        _ownerAssembly = ownerAssembly;
    }

    internal enum TaskKind
    {
        Delayed,
        Periodic,
        Coroutine,
    }

    /// <summary>
    /// Gets a value indicating whether the task will still run (it has neither finished nor been cancelled).
    /// </summary>
    public bool IsRunning => _isRunning;

    /// <summary>
    /// Gets a value indicating whether a round restart cancels the task.
    /// </summary>
    public bool CancelOnRoundRestart { get; }

    internal TaskKind Kind { get; }

    internal float Delay { get; }

    internal float NextRun { get; set; }

    internal Plugin OwnerPlugin
    {
        get
        {
            if (!_ownerResolved)
            {
                _ownerPlugin = PluginLoader.GetOwner(_ownerAssembly);
                _ownerResolved = true;
            }

            return _ownerPlugin;
        }
    }

    /// <summary>
    /// Stops the task. Safe to call from any thread, more than once, or from inside the task itself.
    /// </summary>
    public void Cancel() => _isRunning = false;

    internal void Run(float now)
    {
        switch (Kind)
        {
            case TaskKind.Delayed:
                _isRunning = false;
                Invoke();
                break;

            case TaskKind.Periodic:
                // Skip missed runs instead of firing them in a burst after a hitch.
                NextRun = Math.Max(NextRun + _interval, now);
                Invoke();
                break;

            case TaskKind.Coroutine:
                Step(now);
                break;
        }
    }

    private void Invoke()
    {
        try
        {
            _action();
        }
        catch (Exception e)
        {
            LogFailure(e);
        }
    }

    private void Step(float now)
    {
        try
        {
            if (!_coroutine.MoveNext())
            {
                _isRunning = false;
                return;
            }

            NextRun = now + Math.Max(0f, _coroutine.Current);
        }
        catch (Exception e)
        {
            _isRunning = false;
            LogFailure(e);
        }
    }

    private void LogFailure(Exception exception)
    {
        try
        {
            string target = _action != null
                ? $"{_action.Method.DeclaringType?.FullName}.{_action.Method.Name}"
                : _coroutine.GetType().FullName;
            string what = Kind == TaskKind.Coroutine ? "Coroutine" : "Scheduled task";
            string stopped = Kind == TaskKind.Coroutine ? " and was stopped" : string.Empty;
            ConsoleLogger.Error($"{what} {target} threw{stopped}:\n{exception}", PluginLoader.GetOwnerName(_ownerAssembly));
        }
        catch
        {
            // Logging must never take the game down.
        }
    }
}

/// <summary>
/// Drives <see cref="Timing"/> once per frame. Lives on a hidden object that survives scene reloads.
/// </summary>
internal sealed class TimingDriver : MonoBehaviour
{
    private static TimingDriver _instance;

    public static void Ensure()
    {
        if (_instance != null)
            return;

        GameObject host = new("LegacyLab.Timing");
        DontDestroyOnLoad(host);
        _instance = host.AddComponent<TimingDriver>();

        if (_instance == null)
            ConsoleLogger.Error("[Timing] Could not add the timing component; scheduled tasks will not run.");
    }

    private void Update()
    {
        try
        {
            Timing.Tick();
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[Timing] Update failed: {e}");
        }
    }
}
