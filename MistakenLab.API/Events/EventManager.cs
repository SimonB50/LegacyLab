using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace MistakenLab.API.Events;

public static class EventManager
{
    private sealed class BoundEvent
    {
        public EventInfo Event { get; }

        public Delegate Delegate { get; }

        public BoundEvent(EventInfo @event, Delegate @delegate)
        {
            Event = @event;
            Delegate = @delegate;
        }
    }

    private static readonly List<object> Handlers = new();

    private static readonly Dictionary<object, List<BoundEvent>> BoundDelegates = new();

    private static readonly Type[] EventClasses =
    {
        typeof(ServerEvents),
        typeof(PlayerEvents),
        typeof(WarheadEvents),
        typeof(IntercomEvents),
        typeof(RoundEvents),
        typeof(DecontaminationEvents),
        typeof(Scp914Events),
    };

    private static readonly EventInfo[] AllEvents = EventClasses.SelectMany(x => x.GetEvents()).ToArray();

    public static void RegisterHandler(object handler)
    {
        if (handler == null || Handlers.Contains(handler))
        {
            return;
        }

        Handlers.Add(handler);

        var boundList = new List<BoundEvent>();
        BoundDelegates[handler] = boundList;

        foreach (MethodInfo method in GetCandidateMethods(handler))
        {
            BindEvent(handler, method, boundList);
        }
    }

    public static void UnregisterHandler(object handler)
    {
        if (handler == null)
        {
            return;
        }

        Handlers.Remove(handler);

        if (BoundDelegates.TryGetValue(handler, out var list))
        {
            foreach (BoundEvent bound in list)
            {
                bound.Event.RemoveEventHandler(null, bound.Delegate);
            }

            BoundDelegates.Remove(handler);
        }
    }

    public static void UnregisterAll()
    {
        foreach (object handler in Handlers.ToList())
        {
            UnregisterHandler(handler);
        }

        Handlers.Clear();
        BoundDelegates.Clear();
    }

    private static IEnumerable<MethodInfo> GetCandidateMethods(object handler)
    {
        if (handler == null)
        {
            yield break;
        }

        Type type = handler.GetType();

        if (handler is EventModule)
        {
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (method.DeclaringType != typeof(EventModule) && method.DeclaringType != typeof(object))
                {
                    yield return method;
                }
            }
        }
        else
        {
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public))
            {
                if (method.DeclaringType != typeof(object))
                {
                    yield return method;
                }
            }
        }
    }

    private static void BindEvent(object handler, MethodInfo method, List<BoundEvent> boundList)
    {
        foreach (EventInfo ev in AllEvents)
        {
            Type delegateType = ev.EventHandlerType;
            MethodInfo invoke = delegateType.GetMethod("Invoke");

            if (invoke == null)
            {
                continue;
            }

            ParameterInfo[] eventParams = invoke.GetParameters();
            ParameterInfo[] methodParams = method.GetParameters();

            if (eventParams.Length != methodParams.Length)
            {
                continue;
            }

            bool match = true;
            for (int i = 0; i < eventParams.Length; i++)
            {
                if (eventParams[i].ParameterType != methodParams[i].ParameterType)
                {
                    match = false;
                    break;
                }
            }

            if (!match)
            {
                continue;
            }

            string expectedName = method.Name.StartsWith("On") ? method.Name.Substring(2) : method.Name;
            string nameWithoutPrefix = expectedName
                .Replace("Warhead", string.Empty)
                .Replace("Intercom", string.Empty)
                .Replace("Round", string.Empty)
                .Replace("Decontamination", string.Empty)
                .Replace("Scp914", string.Empty);
            bool nameMatch = string.Equals(expectedName, ev.Name, StringComparison.OrdinalIgnoreCase)
                || string.Equals("Player" + expectedName, ev.Name, StringComparison.OrdinalIgnoreCase)
                || string.Equals("Server" + expectedName, ev.Name, StringComparison.OrdinalIgnoreCase)
                || string.Equals("Warhead" + expectedName, ev.Name, StringComparison.OrdinalIgnoreCase)
                || string.Equals("Intercom" + expectedName, ev.Name, StringComparison.OrdinalIgnoreCase)
                || string.Equals("Round" + expectedName, ev.Name, StringComparison.OrdinalIgnoreCase)
                || string.Equals("Decontamination" + expectedName, ev.Name, StringComparison.OrdinalIgnoreCase)
                || string.Equals("Scp914" + expectedName, ev.Name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(expectedName, ev.Name + "Warhead", StringComparison.OrdinalIgnoreCase)
                || string.Equals(expectedName, ev.Name + "Intercom", StringComparison.OrdinalIgnoreCase)
                || string.Equals(expectedName, ev.Name + "Round", StringComparison.OrdinalIgnoreCase)
                || string.Equals(expectedName, ev.Name + "Decontamination", StringComparison.OrdinalIgnoreCase)
                || string.Equals(expectedName, ev.Name + "Scp914", StringComparison.OrdinalIgnoreCase)
                || string.Equals(nameWithoutPrefix, ev.Name, StringComparison.OrdinalIgnoreCase);

            if (!nameMatch)
            {
                continue;
            }

            Delegate d = Delegate.CreateDelegate(delegateType, handler, method);
            ev.AddEventHandler(null, d);
            boundList.Add(new BoundEvent(ev, d));
        }
    }
}
