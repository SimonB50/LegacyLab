using System;

using MistakenLab.API.Events.EventArgs.Intercom;

namespace MistakenLab.API.Events;

public class IntercomEvents
{
    public static event Action<IntercomSpeakingEventArgs> Speaking;

    public static event Action<IntercomSpeechEndedEventArgs> SpeechEnded;

    public static void OnSpeaking(IntercomSpeakingEventArgs ev) => Speaking?.Invoke(ev);

    public static void OnSpeechEnded(IntercomSpeechEndedEventArgs ev) => SpeechEnded?.Invoke(ev);
}
