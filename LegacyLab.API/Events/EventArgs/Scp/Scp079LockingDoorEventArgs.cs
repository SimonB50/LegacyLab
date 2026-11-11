using DoorWrapper = LegacyLab.API.Features.Wrappers.Door;
using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-079 locks a door. Available on v8+.
/// </summary>
/// <remarks>
/// Raised after the game's checks (enough energy, the door is not locked yet). Cancelling leaves the door unlocked and
/// no energy is spent. Unlocking is not reported.
/// </remarks>
public class Scp079LockingDoorEventArgs
{
    public Scp079LockingDoorEventArgs(PlayerWrapper scp079, DoorWrapper door)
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
