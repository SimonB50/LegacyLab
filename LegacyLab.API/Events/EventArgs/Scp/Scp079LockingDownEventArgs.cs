using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;
using RoomWrapper = LegacyLab.API.Features.Wrappers.Room;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-079 locks down the room it is looking at. Available on v8+.
/// </summary>
/// <remarks>
/// Raised after the game's checks (enough energy, no destroyed doors, not on cooldown). Cancelling prevents the
/// lockdown and no energy is spent.
/// </remarks>
public class Scp079LockingDownEventArgs
{
    public Scp079LockingDownEventArgs(PlayerWrapper scp079, RoomWrapper room)
    {
        Scp079 = scp079;
        Room = room;
    }

    /// <summary>
    /// Gets the SCP-079 player.
    /// </summary>
    public PlayerWrapper Scp079 { get; }

    /// <summary>
    /// Gets the room being locked down, or <see langword="null"/> when it cannot be resolved.
    /// </summary>
    public RoomWrapper Room { get; }

    public bool IsAllowed { get; set; } = true;
}
