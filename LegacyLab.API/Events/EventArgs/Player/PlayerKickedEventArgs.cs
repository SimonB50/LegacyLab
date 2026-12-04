namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// A player was kicked through the game's kick flow.
/// </summary>
public class PlayerKickedEventArgs
{
    public PlayerKickedEventArgs(Features.Wrappers.Player player, string reason, Features.Wrappers.Player issuer, string issuerName)
    {
        Player = player;
        Reason = reason;
        Issuer = issuer;
        IssuerName = issuerName ?? issuer?.Nickname ?? "Server";
    }

    public Features.Wrappers.Player Player { get; }

    public string Reason { get; }

    public Features.Wrappers.Player Issuer { get; }

    public string IssuerName { get; }
}
