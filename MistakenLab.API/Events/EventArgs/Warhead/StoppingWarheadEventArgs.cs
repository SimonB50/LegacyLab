using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Warhead;

public class StoppingWarheadEventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public bool IsAllowed { get; set; } = true;

    public StoppingWarheadEventArgs(PlayerWrapper player)
    {
        this.Player = player;
    }
}
