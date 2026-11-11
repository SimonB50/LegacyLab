using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-106 teleports to its portal. Available on v6-v11.
/// </summary>
/// <remarks>
/// Raised after the game's checks (a portal exists, not already teleporting). Cancelling keeps SCP-106 in place. v5
/// teleports on the client. The portal mechanic was replaced by the Hunter's Atlas in v12.
/// </remarks>
public class Scp106TeleportingEventArgs
{
    public Scp106TeleportingEventArgs(PlayerWrapper scp106, float positionX, float positionY, float positionZ)
    {
        Scp106 = scp106;
        PositionX = positionX;
        PositionY = positionY;
        PositionZ = positionZ;
    }

    /// <summary>
    /// Gets the SCP-106 player.
    /// </summary>
    public PlayerWrapper Scp106 { get; }

    /// <summary>
    /// Gets the X coordinate of the portal.
    /// </summary>
    public float PositionX { get; }

    /// <summary>
    /// Gets the Y coordinate of the portal.
    /// </summary>
    public float PositionY { get; }

    /// <summary>
    /// Gets the Z coordinate of the portal.
    /// </summary>
    public float PositionZ { get; }

    public bool IsAllowed { get; set; } = true;
}
