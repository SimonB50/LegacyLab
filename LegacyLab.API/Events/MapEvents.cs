using System;

using LegacyLab.API.Events.EventArgs.Map;

namespace LegacyLab.API.Events;

public class MapEvents
{
    public static event Action<ExplodingGrenadeEventArgs> ExplodingGrenade;

    public static event Action<GeneratorActivatedEventArgs> GeneratorActivated;

    public static void OnExplodingGrenade(ExplodingGrenadeEventArgs ev) => ExplodingGrenade.InvokeSafely(ev);

    public static void OnGeneratorActivated(GeneratorActivatedEventArgs ev) => GeneratorActivated.InvokeSafely(ev);
}
