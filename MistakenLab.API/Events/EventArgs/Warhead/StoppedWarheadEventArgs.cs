using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Warhead;

public class StoppedWarheadEventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public StoppedWarheadEventArgs(PlayerWrapper player)
    {
        this.Player = player;
    }
}
