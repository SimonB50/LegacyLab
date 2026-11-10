using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

using LegacyLab.API.Features;
using LegacyLab.API.Loader.Plugin;

namespace LegacyLab.API.Events;

/// <summary>
/// Invokes event delegates so that an exception thrown by one handler is logged and does not prevent the remaining
/// handlers (or the game code that raised the event) from running.
/// </summary>
internal static class EventInvoker
{
    /// <summary>
    /// Invokes every handler of a parameterless event.
    /// </summary>
    /// <param name="handlers">The event's delegate, may be <see langword="null"/>.</param>
    /// <param name="eventName">The raising method name, filled in by the compiler.</param>
    public static void InvokeSafely(this Action handlers, [CallerMemberName] string eventName = null)
    {
        if (handlers == null)
            return;

        Delegate[] list = InvocationListCache<Action>.Get(handlers);
        for (int i = 0; i < list.Length; i++)
        {
            try
            {
                ((Action)list[i])();
            }
            catch (Exception e)
            {
                LogFailure(list[i], eventName, e);
            }
        }
    }

    /// <summary>
    /// Invokes every handler of an event with arguments.
    /// </summary>
    /// <typeparam name="T">The event arguments type.</typeparam>
    /// <param name="handlers">The event's delegate, may be <see langword="null"/>.</param>
    /// <param name="ev">The event arguments.</param>
    /// <param name="eventName">The raising method name, filled in by the compiler.</param>
    public static void InvokeSafely<T>(this Action<T> handlers, T ev, [CallerMemberName] string eventName = null)
    {
        if (handlers == null)
            return;

        Delegate[] list = InvocationListCache<Action<T>>.Get(handlers);
        for (int i = 0; i < list.Length; i++)
        {
            try
            {
                ((Action<T>)list[i])(ev);
            }
            catch (Exception e)
            {
                LogFailure(list[i], eventName, e);
            }
        }
    }

    private static void LogFailure(Delegate handler, string eventName, Exception exception)
    {
        try
        {
            MethodInfo method = handler.Method;
            string owner = FindOwner(method.DeclaringType?.Assembly);
            string target = $"{method.DeclaringType?.FullName}.{method.Name}";
            string name = eventName != null && eventName.StartsWith("On", StringComparison.Ordinal) ? eventName.Substring(2) : eventName;

            ConsoleLogger.Error($"Handler {target} threw while handling event '{name}':\n{exception}", owner);
        }
        catch
        {
            // Logging must never take the game down.
        }
    }

    private static string FindOwner(Assembly assembly)
    {
        if (assembly == null)
            return ConsoleLogger.DefaultPrefix;

        foreach (KeyValuePair<Plugin, Assembly> pair in PluginLoader.Plugins)
        {
            if (pair.Value == assembly || pair.Key.GetType().Assembly == assembly)
                return pair.Key.Name;
        }

        return assembly.GetName().Name;
    }

    /// <summary>
    /// Remembers the invocation list of the last delegate seen for <typeparamref name="TDelegate"/>.
    /// </summary>
    /// <remarks>
    /// Delegates are immutable and an event's backing delegate only changes when its subscriptions change, so hot events
    /// (e.g. position sync, raised every frame for every player) reuse the cached array instead of allocating one per call.
    /// </remarks>
    private static class InvocationListCache<TDelegate>
        where TDelegate : Delegate
    {
        private static Entry _last;

        public static Delegate[] Get(TDelegate handlers)
        {
            Entry entry = _last;
            if (entry != null && ReferenceEquals(entry.Source, handlers))
                return entry.List;

            entry = new Entry(handlers, handlers.GetInvocationList());
            _last = entry;
            return entry.List;
        }

        private sealed class Entry
        {
            public Entry(Delegate source, Delegate[] list)
            {
                Source = source;
                List = list;
            }

            public Delegate Source { get; }

            public Delegate[] List { get; }
        }
    }
}
