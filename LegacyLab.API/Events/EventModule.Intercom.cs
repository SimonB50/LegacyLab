using LegacyLab.API.Events.EventArgs.Intercom;

namespace LegacyLab.API.Events;

public partial class EventModule
{
    public virtual void OnIntercomSpeaking(IntercomSpeakingEventArgs ev)
    {
    }

    public virtual void OnIntercomSpeechEnded(IntercomSpeechEndedEventArgs ev)
    {
    }
}
