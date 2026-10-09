using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MistakenLab.API.Events;

public abstract partial class EventModule
{
    private static readonly List<EventModule> Modules = new List<EventModule>();

    protected EventModule() => Modules.Add(this);

    public static void RegisterAll()
    {
        foreach (EventModule module in Modules)
        {
            EventManager.RegisterHandler(module);
        }
    }

    public static void UnregisterAll()
    {
        foreach (EventModule module in Modules)
        {
            EventManager.UnregisterHandler(module);
        }
    }
}
