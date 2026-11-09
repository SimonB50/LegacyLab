using DoorWrapper = LegacyLab.API.Features.Wrappers.Door;
using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Player;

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
