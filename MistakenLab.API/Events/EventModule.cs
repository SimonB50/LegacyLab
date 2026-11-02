using System.Collections.Generic;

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

        Modules.Clear();
    }
}
