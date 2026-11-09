using DoorWrapper = LegacyLab.API.Features.Wrappers.Door;
using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Player;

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
