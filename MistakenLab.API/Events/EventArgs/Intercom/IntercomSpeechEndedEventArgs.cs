using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Intercom;

public class IntercomSpeechEndedEventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public IntercomSpeechEndedEventArgs(PlayerWrapper player)
    {
        this.Player = player;
    }
}
