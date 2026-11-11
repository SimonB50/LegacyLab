namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// Raised when SCP-106 catches a player and is about to send them to the pocket dimension. Available on all versions.
/// </summary>
/// <remarks>
/// Raised after the game's range/line-of-sight checks. Cancelling stops the whole attack (no damage, no teleport).
/// v5-v11: not raised while SCP-106 is recontained (its attack then kills instead). v13: the first hit only applies
/// corrosion; the event is raised for the hit that actually teleports.
/// </remarks>
public class PlayerEnteringPocketDimensionEventArgs
{
    public PlayerEnteringPocketDimensionEventArgs(Features.Wrappers.Player player, Features.Wrappers.Player scp106)
    {
        Player = player;
        Scp106 = scp106;
    }

    /// <summary>
    /// Gets the player being caught.
    /// </summary>
    public Features.Wrappers.Player Player { get; }

    /// <summary>
    /// Gets the SCP-106 player.
    /// </summary>
    public Features.Wrappers.Player Scp106 { get; }

    public bool IsAllowed { get; set; } = true;
}
