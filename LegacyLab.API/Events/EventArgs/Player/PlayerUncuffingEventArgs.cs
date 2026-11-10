namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// Raised before a handcuffed player is released. Available on all versions.
/// </summary>
/// <remarks>
/// Covers players freed by someone and automatic releases. <see cref="IsAutomatic"/> releases (the cuffer died, lost
/// the disarmer or walked too far away; v9+) cannot be cancelled: the game re-checks them constantly, so
/// <see cref="IsAllowed"/> is ignored for them.
/// </remarks>
public class PlayerUncuffingEventArgs
{
    public PlayerUncuffingEventArgs(Features.Wrappers.Player target, Features.Wrappers.Player cuffer, bool isAutomatic)
    {
        Target = target;
        Cuffer = cuffer;
        IsAutomatic = isAutomatic;
    }

    /// <summary>
    /// Gets the player being released.
    /// </summary>
    public Features.Wrappers.Player Target { get; }

    /// <summary>
    /// Gets the player who had handcuffed <see cref="Target"/>, or <see langword="null"/> if they already left.
    /// </summary>
    public Features.Wrappers.Player Cuffer { get; }

    /// <summary>
    /// Gets a value indicating whether the game releases the player on its own (cuffer dead, disarmer lost, too far away).
    /// </summary>
    public bool IsAutomatic { get; }

    /// <summary>
    /// Gets or sets a value indicating whether the release happens. Ignored when <see cref="IsAutomatic"/> is <see langword="true"/>.
    /// </summary>
    public bool IsAllowed { get; set; } = true;
}
