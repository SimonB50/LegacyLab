using System;

using LegacyLab.API.Events.EventArgs.Map;

namespace LegacyLab.API.Events;

public class MapEvents
{
    public static event Action<ExplodingGrenadeEventArgs> ExplodingGrenade;

    public static void OnExplodingGrenade(ExplodingGrenadeEventArgs ev) => ExplodingGrenade.InvokeSafely(ev);
}
