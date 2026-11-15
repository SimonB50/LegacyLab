namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// A player is flipping a coin (<c>v11+</c>). The result is already drawn and can be changed.
/// </summary>
public class PlayerUsingCoinEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public Features.Wrappers.Item Item { get; }

    /// <summary>
    /// Gets or sets whether the coin lands on tails (<see langword="false"/> = heads).
    /// </summary>
    public bool IsTails { get; set; }

    /// <summary>
    /// Gets or sets whether the flip happens. A cancelled flip shows no animation to anyone.
    /// </summary>
    public bool IsAllowed { get; set; } = true;

    public PlayerUsingCoinEventArgs(Features.Wrappers.Player player, Features.Wrappers.Item item, bool isTails)
    {
        Player = player;
        Item = item;
        IsTails = isTails;
    }
}
