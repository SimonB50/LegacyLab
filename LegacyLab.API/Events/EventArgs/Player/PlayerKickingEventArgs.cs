namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// A player is about to be kicked through the game's kick flow (Remote Admin kick, a ban of length 0,
/// <see cref="Features.Wrappers.Player.Kick(string)"/>).
/// </summary>
public class PlayerKickingEventArgs
{
    public PlayerKickingEventArgs(Features.Wrappers.Player player, string reason, Features.Wrappers.Player issuer, string issuerName)
    {
        Player = player;
        Reason = reason;
        Issuer = issuer;
        IssuerName = issuerName ?? issuer?.Nickname ?? "Server";
    }

    public Features.Wrappers.Player Player { get; }

    /// <summary>
    /// Gets or sets the reason shown to the player. Not applied to kicks from the Remote Admin <c>BAN</c> command
    /// (duration 0), which keep the admin's reason; cancelling works there.
    /// </summary>
    public string Reason { get; set; }

    /// <summary>
    /// Gets the issuing player, or <see langword="null"/> for the server console or when the version does not say.
    /// </summary>
    public Features.Wrappers.Player Issuer { get; }

    /// <summary>
    /// Gets the issuer name (v5-v6 always "Server").
    /// </summary>
    public string IssuerName { get; }

    public bool IsAllowed { get; set; } = true;
}
