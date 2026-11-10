using LegacyLab.API.Events.EventArgs.Map;

namespace LegacyLab.API.Events;

public partial class EventModule
{
    public virtual void OnExplodingGrenade(ExplodingGrenadeEventArgs ev)
    {
    }

    public virtual void OnGeneratorActivated(GeneratorActivatedEventArgs ev)
    {
    }
}
