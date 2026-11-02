using DoorWrapper = MistakenLab.API.Features.Wrappers.Door;
using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Player;

public class InteractingDoorEventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public DoorWrapper Door { get; }

    public bool CanOpen { get; set; }

    public bool IsAllowed { get; set; } = true;

    public InteractingDoorEventArgs(PlayerWrapper player, DoorWrapper door, bool canOpen)
    {
        this.Player = player;
        this.Door = door;
        this.CanOpen = canOpen;
    }
}
