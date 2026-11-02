using DoorWrapper = MistakenLab.API.Features.Wrappers.Door;
using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Player;

public class InteractedDoorEventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public DoorWrapper Door { get; }

    public bool IsOpen { get; }

    public InteractedDoorEventArgs(PlayerWrapper player, DoorWrapper door, bool isOpen)
    {
        this.Player = player;
        this.Door = door;
        this.IsOpen = isOpen;
    }
}
