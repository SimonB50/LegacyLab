using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MistakenLab.API.Events;

public abstract partial class EventModule
{
    public void RegisterAll() => EventManager.RegisterHandler(this);

    public void UnregisterAll() => EventManager.UnregisterHandler(this);
}
