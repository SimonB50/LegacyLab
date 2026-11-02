using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Intercom;

public class IntercomSpeakingEventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public bool IsAllowed { get; set; } = true;

    public IntercomSpeakingEventArgs(PlayerWrapper player)
    {
        this.Player = player;
    }
}
