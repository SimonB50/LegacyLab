using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-106 creates its portal. Available on v5-v11.
/// </summary>
/// <remarks>
/// Raised after the game's checks (on the ground, not going through the portal). Cancelling keeps the previous portal.
/// The portal mechanic was replaced by the Hunter's Atlas in v12 (<see cref="ScpEvents.Scp106UsingHuntersAtlas"/>).
/// </remarks>
public class Scp106CreatingPortalEventArgs
{
    public Scp106CreatingPortalEventArgs(PlayerWrapper scp106, float positionX, float positionY, float positionZ)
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
    /// Gets the X coordinate of the new portal.
    /// </summary>
    public float PositionX { get; }

    /// <summary>
    /// Gets the Y coordinate of the new portal.
    /// </summary>
    public float PositionY { get; }

    /// <summary>
    /// Gets the Z coordinate of the new portal.
    /// </summary>
    public float PositionZ { get; }

    public bool IsAllowed { get; set; } = true;
}
