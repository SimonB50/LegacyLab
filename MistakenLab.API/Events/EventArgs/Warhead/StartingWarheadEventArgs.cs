using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Warhead;

public class StartingWarheadEventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public bool IsAuto { get; }

    public bool IsAllowed { get; set; } = true;

    public StartingWarheadEventArgs(PlayerWrapper player, bool isAuto)
    {
        this.Player = player;
        this.IsAuto = isAuto;
    }
}
