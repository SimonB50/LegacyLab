using DoorWrapper = LegacyLab.API.Features.Wrappers.Door;
using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-079 opens or closes a door. Available on v8+.
/// </summary>
/// <remarks>
/// Raised after the game's checks (enough energy, the door is not locked against SCP-079 or moving). Cancelling leaves
/// the door as it is and no energy is spent. v10+: <see cref="PlayerEvents.InteractingDoor"/> is raised afterwards as
/// well, with SCP-079 as the player.
/// </remarks>
public class Scp079InteractingDoorEventArgs
{
    public Scp079InteractingDoorEventArgs(PlayerWrapper scp079, DoorWrapper door)
    {
        Scp079 = scp079;
        Door = door;
    }

    /// <summary>
    /// Gets the SCP-079 player.
    /// </summary>
    public PlayerWrapper Scp079 { get; }

    /// <summary>
    /// Gets the door.
    /// </summary>
    public DoorWrapper Door { get; }

    public bool IsAllowed { get; set; } = true;
}
