namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// Raised before a player is handcuffed (disarmed). Available on all versions.
/// </summary>
/// <remarks>
/// Raised only once the game's own checks (distance, held item, teams) passed. Setting <see cref="IsAllowed"/> to
/// <see langword="false"/> leaves <see cref="Target"/> free (on v5-v8 their inventory is not dropped either).
/// </remarks>
public class PlayerHandcuffingEventArgs
{
    public PlayerHandcuffingEventArgs(Features.Wrappers.Player cuffer, Features.Wrappers.Player target)
    {
        Cuffer = cuffer;
        Target = target;
    }

    /// <summary>
    /// Gets the player applying the handcuffs, or <see langword="null"/> if unknown (e.g. set by another plugin).
    /// </summary>
    public Features.Wrappers.Player Cuffer { get; }

    /// <summary>
    /// Gets the player being handcuffed.
    /// </summary>
    public Features.Wrappers.Player Target { get; }

    public bool IsAllowed { get; set; } = true;
}
