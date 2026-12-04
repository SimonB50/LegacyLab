using System;

using LegacyLab.API.Events.EventArgs.Map;
using LegacyLab.API.Features;

namespace LegacyLab.API.Events;

public class MapEvents
{
    public static event Action<ExplodingGrenadeEventArgs> ExplodingGrenade;

    [SupportedVersions(8)]
    public static event Action<GeneratorActivatedEventArgs> GeneratorActivated;

    public static void OnExplodingGrenade(ExplodingGrenadeEventArgs ev) => ExplodingGrenade.InvokeSafely(ev);

    public static void OnGeneratorActivated(GeneratorActivatedEventArgs ev) => GeneratorActivated.InvokeSafely(ev);
}
