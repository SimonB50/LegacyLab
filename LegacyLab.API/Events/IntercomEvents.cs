using System;

using LegacyLab.API.Events.EventArgs.Intercom;

namespace LegacyLab.API.Events;

public class IntercomEvents
{
    public static event Action<IntercomSpeakingEventArgs> Speaking;

    public static event Action<IntercomSpeechEndedEventArgs> SpeechEnded;

    public static void OnSpeaking(IntercomSpeakingEventArgs ev) => Speaking.InvokeSafely(ev);

    public static void OnSpeechEnded(IntercomSpeechEndedEventArgs ev) => SpeechEnded.InvokeSafely(ev);
}
