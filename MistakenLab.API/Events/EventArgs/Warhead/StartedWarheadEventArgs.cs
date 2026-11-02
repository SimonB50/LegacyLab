using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Warhead;

public class StartedWarheadEventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public bool IsAuto { get; }

    public StartedWarheadEventArgs(PlayerWrapper player, bool isAuto)
    {
        this.Player = player;
        this.IsAuto = isAuto;
    }
}
