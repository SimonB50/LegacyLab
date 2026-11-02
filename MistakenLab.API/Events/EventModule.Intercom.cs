using MistakenLab.API.Events.EventArgs.Intercom;

namespace MistakenLab.API.Events;

public partial class EventModule
{
    public virtual void OnIntercomSpeaking(IntercomSpeakingEventArgs ev)
    {
    }

    public virtual void OnIntercomSpeechEnded(IntercomSpeechEndedEventArgs ev)
    {
    }
}
