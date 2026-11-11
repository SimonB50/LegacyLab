using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-173 blinks (teleports). Available on v11+.
/// </summary>
/// <remarks>
/// Raised after the game's checks (blink ready, distance, free space). Cancelling keeps SCP-173 in place and the blink
/// ready. v5-v10 blink on the client.
/// </remarks>
public class Scp173BlinkingEventArgs
{
    public Scp173BlinkingEventArgs(PlayerWrapper scp173, float positionX, float positionY, float positionZ)
    {
        Scp173 = scp173;
        PositionX = positionX;
        PositionY = positionY;
        PositionZ = positionZ;
    }

    /// <summary>
    /// Gets the SCP-173 player.
    /// </summary>
    public PlayerWrapper Scp173 { get; }

    /// <summary>
    /// Gets the X coordinate of the blink destination.
    /// </summary>
    public float PositionX { get; }

    /// <summary>
    /// Gets the Y coordinate of the blink destination.
    /// </summary>
    public float PositionY { get; }

    /// <summary>
    /// Gets the Z coordinate of the blink destination.
    /// </summary>
    public float PositionZ { get; }

    public bool IsAllowed { get; set; } = true;
}
