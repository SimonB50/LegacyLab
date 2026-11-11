namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-049 finishes reviving a dead player, right before the player becomes SCP-049-2. Available on all
/// versions.
/// </summary>
/// <remarks>
/// Raised after the game's own checks (the body belongs to a spectator, the revive was started on this body, ...).
/// Cancelling leaves the player dead and the body in place.
/// </remarks>
public class Scp049RevivingEventArgs
{
    public Scp049RevivingEventArgs(Features.Wrappers.Player scp049, Features.Wrappers.Player target)
    {
        Scp049 = scp049;
        Target = target;
    }

    /// <summary>
    /// Gets the SCP-049 player.
    /// </summary>
    public Features.Wrappers.Player Scp049 { get; }

    /// <summary>
    /// Gets the dead player being revived.
    /// </summary>
    public Features.Wrappers.Player Target { get; }

    public bool IsAllowed { get; set; } = true;
}
