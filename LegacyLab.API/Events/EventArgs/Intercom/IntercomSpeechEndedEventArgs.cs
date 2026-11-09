using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Intercom;

public class IntercomSpeechEndedEventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public IntercomSpeechEndedEventArgs(PlayerWrapper player)
    {
        this.Player = player;
    }
}
