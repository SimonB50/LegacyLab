using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;
using RoomWrapper = LegacyLab.API.Features.Wrappers.Room;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-106 submerges to travel with the Hunter's Atlas. Available on v12+.
/// </summary>
/// <remarks>
/// Raised after the game's checks (cooldown, enough vigor for the distance). Cancelling keeps SCP-106 above ground.
/// </remarks>
public class Scp106UsingHuntersAtlasEventArgs
{
    public Scp106UsingHuntersAtlasEventArgs(PlayerWrapper scp106, float positionX, float positionY, float positionZ, RoomWrapper room)
    {
        Scp106 = scp106;
        PositionX = positionX;
        PositionY = positionY;
        PositionZ = positionZ;
        Room = room;
    }

    /// <summary>
    /// Gets the SCP-106 player.
    /// </summary>
    public PlayerWrapper Scp106 { get; }

    /// <summary>
    /// Gets the X coordinate of the destination.
    /// </summary>
    public float PositionX { get; }

    /// <summary>
    /// Gets the Y coordinate of the destination.
    /// </summary>
    public float PositionY { get; }

    /// <summary>
    /// Gets the Z coordinate of the destination.
    /// </summary>
    public float PositionZ { get; }

    /// <summary>
    /// Gets the destination room, or <see langword="null"/> when it cannot be resolved.
    /// </summary>
    public RoomWrapper Room { get; }

    public bool IsAllowed { get; set; } = true;
}
