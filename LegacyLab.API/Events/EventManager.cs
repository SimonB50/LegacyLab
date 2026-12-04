using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using LegacyLab.API.Features;

namespace LegacyLab.API.Events;

/// <summary>
/// Binds handler objects (usually <see cref="EventModule"/>s) to the static events exposed by the <c>*Events</c> classes.
/// </summary>
/// <remarks>
/// A handler method <c>On{X}</c> is bound to event <c>E</c> declared in <c>{Category}Events</c> when its parameters match the
/// event's delegate and its name is one of: <c>On{E}</c>, <c>On{Category}{E}</c>, <c>On{E}{Category}</c> or any other
/// placement of <c>{Category}</c> inside <c>{X}</c> (e.g. <c>OnChangingWarheadLever</c> → <c>WarheadEvents.ChangingLever</c>).
/// Every method is bound to at most one event, so handlers are never invoked twice for the same occurrence.
/// </remarks>
public static class EventManager
{
    private static readonly Type[] EventClasses =
    {
        typeof(ServerEvents),
        typeof(RoundEvents),
        typeof(PlayerEvents),
        typeof(WarheadEvents),
        typeof(IntercomEvents),
        typeof(DecontaminationEvents),
        typeof(Scp914Events),
        typeof(MapEvents),
        typeof(ScpEvents),
    };

    private static readonly EventDescriptor[] AllEvents = EventClasses
        .SelectMany(type => type.GetEvents().Select(ev => new EventDescriptor(type, ev)))
        .ToArray();

    private static readonly Dictionary<object, List<BoundEvent>> BoundHandlers = new();

    /// <summary>
    /// Subscribes every matching method of <paramref name="handler"/> to its event.
    /// </summary>
    /// <param name="handler">The handler instance.</param>
    public static void RegisterHandler(object handler)
    {
        if (handler == null || BoundHandlers.ContainsKey(handler))
            return;

        List<BoundEvent> bound = new();

        foreach (MethodInfo method in GetCandidateMethods(handler))
        {
            EventDescriptor target = AllEvents.FirstOrDefault(ev => ev.Matches(method));
            if (target == null)
                continue;

            if (!VersionSupport.IsSupported(target.Event))
                VersionSupport.ReportEvent(target.Event, method, handler);

            Delegate @delegate = Delegate.CreateDelegate(target.Event.EventHandlerType, handler, method);
            target.Event.AddEventHandler(null, @delegate);
            bound.Add(new BoundEvent(target.Event, @delegate));
        }

        BoundHandlers[handler] = bound;

        if (handler is EventModule module)
            module.OnLoad();
    }

    /// <summary>
    /// Removes every subscription previously created for <paramref name="handler"/>.
    /// </summary>
    /// <param name="handler">The handler instance.</param>
    public static void UnregisterHandler(object handler)
    {
        if (handler == null || !BoundHandlers.TryGetValue(handler, out List<BoundEvent> bound))
            return;

        if (handler is EventModule module)
            module.OnUnload();

        foreach (BoundEvent entry in bound)
            entry.Event.RemoveEventHandler(null, entry.Delegate);

        BoundHandlers.Remove(handler);
    }

    /// <summary>
    /// Removes every registered handler.
    /// </summary>
    public static void UnregisterAll()
    {
        foreach (object handler in BoundHandlers.Keys.ToList())
            UnregisterHandler(handler);
    }

    private static IEnumerable<MethodInfo> GetCandidateMethods(object handler)
    {
        // EventModule overrides may be non-public; arbitrary handler objects only expose public methods.
        bool isModule = handler is EventModule;
        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | (isModule ? BindingFlags.NonPublic : 0);

        return handler.GetType()
            .GetMethods(flags)
            .Where(method => method.DeclaringType != typeof(object) && method.DeclaringType != typeof(EventModule));
    }

    private sealed class EventDescriptor
    {
        private readonly string _category;
        private readonly Type[] _parameterTypes;

        public EventDescriptor(Type declaringType, EventInfo @event)
        {
            Event = @event;
            _category = declaringType.Name.Substring(0, declaringType.Name.Length - "Events".Length);
            _parameterTypes = @event.EventHandlerType.GetMethod("Invoke")!.GetParameters().Select(p => p.ParameterType).ToArray();
        }

        public EventInfo Event { get; }

        public bool Matches(MethodInfo method)
        {
            ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Length != _parameterTypes.Length)
                return false;

            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].ParameterType != _parameterTypes[i])
                    return false;
            }

            string name = method.Name.StartsWith("On", StringComparison.Ordinal) ? method.Name.Substring(2) : method.Name;

            return NameEquals(name, Event.Name)
                || NameEquals(_category + name, Event.Name)
                || NameEquals(RemoveFirst(name, _category), Event.Name);
        }

        private static bool NameEquals(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        private static string RemoveFirst(string value, string token)
        {
            int index = value.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            return index < 0 ? value : value.Remove(index, token.Length);
        }
    }

    private sealed class BoundEvent
    {
        public BoundEvent(EventInfo @event, Delegate @delegate)
        {
            Event = @event;
            Delegate = @delegate;
        }

        public EventInfo Event { get; }

        public Delegate Delegate { get; }
    }
}
