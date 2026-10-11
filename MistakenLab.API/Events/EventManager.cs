using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

namespace MistakenLab.API.Events;

public static class EventManager
{
    public static void RegisterHandler(object handler)
    {
        if (Handlers.Contains(handler))
            return;

        Handlers.Add(handler);

        List<MethodInfo> handlers = [.. handler.GetType().GetInterfaces().SelectMany(i => i.GetMethods())];

        foreach (MethodInfo method in handlers)
        {
            BindEvents(handler, method, subscribe: true);
        }
    }

    public static void UnregisterHandler(object handler)
    {
        if (!Handlers.Contains(handler))
            return;

        Handlers.Remove(handler);

        foreach (Type iface in handler.GetType().GetInterfaces())
        {
            foreach (MethodInfo method in iface.GetMethods())
            {
                BindEvents(handler, method, subscribe: false);
            }
        }
    }

    public static void UnregisterAll()
    {
        foreach (object handler in new List<object>(Handlers))
            UnregisterHandler(handler);
    }

    private static readonly List<object> Handlers = new();

    private static readonly Type[] EventClasses =
    {
        typeof(ServerEvents),
        typeof(PlayerEvents),
    };

    private static void BindEvents(object handler, MethodInfo method, bool subscribe)
    {
        foreach (EventInfo ev in EventClasses.SelectMany(x => x.GetEvents()))
        {
            Type delegateType = ev.EventHandlerType;
            MethodInfo invoke = delegateType.GetMethod("Invoke");

            if (invoke == null)
                continue;

            ParameterInfo[] eventParams = invoke.GetParameters();
            ParameterInfo[] methodParams = method.GetParameters();

            if (eventParams.Length != methodParams.Length)
                continue;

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
                continue;

            string expectedName = method.Name.StartsWith("On") ? method.Name.Substring(2) : method.Name;
            if (!string.Equals(expectedName, ev.Name, StringComparison.OrdinalIgnoreCase))
                continue;

            Delegate d = Delegate.CreateDelegate(delegateType, handler, method);

            if (subscribe)
                ev.AddEventHandler(null, d);
            else
                ev.RemoveEventHandler(null, d);
        }
    }
}
