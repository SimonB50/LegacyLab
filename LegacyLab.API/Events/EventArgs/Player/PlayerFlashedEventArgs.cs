namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// Raised before a flash grenade blinds/deafens a player. Available on v11+.
/// </summary>
/// <remarks>
/// Older versions blind players on their own client (v7-v9) or in one server loop without a per-player hook (v10), so
/// the event cannot be raised there; use <c>MapEvents.ExplodingGrenade</c> to cancel the whole flash instead.
/// </remarks>
public class PlayerFlashedEventArgs
{
    public PlayerFlashedEventArgs(Features.Wrappers.Player player, Features.Wrappers.Player thrower)
    {
        Player = player;
        Thrower = thrower;
    }

    /// <summary>
    /// Gets the player in range of the flash.
    /// </summary>
    public Features.Wrappers.Player Player { get; }

    /// <summary>
    /// Gets the player who threw the grenade, or <see langword="null"/> if they left.
    /// </summary>
    public Features.Wrappers.Player Thrower { get; }

    public bool IsAllowed { get; set; } = true;
}
