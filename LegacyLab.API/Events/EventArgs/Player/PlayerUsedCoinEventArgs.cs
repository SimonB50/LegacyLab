namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// A player flipped a coin (<c>v11+</c>); the result was sent to the clients.
/// </summary>
public class PlayerUsedCoinEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public Features.Wrappers.Item Item { get; }

    /// <summary>
    /// Gets whether the coin landed on tails (<see langword="false"/> = heads).
    /// </summary>
    public bool IsTails { get; }

    public PlayerUsedCoinEventArgs(Features.Wrappers.Player player, Features.Wrappers.Item item, bool isTails)
    {
        Player = player;
        Item = item;
        IsTails = isTails;
    }
}
