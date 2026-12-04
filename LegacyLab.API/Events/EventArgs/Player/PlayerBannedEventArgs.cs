using System;

using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// A player on the server was banned through the game's ban flow.
/// </summary>
public class PlayerBannedEventArgs
{
    public PlayerBannedEventArgs(Features.Wrappers.Player player, int duration, string reason)
        : this(player, duration, reason, null, null)
    {
    }

    public PlayerBannedEventArgs(Features.Wrappers.Player player, long duration, string reason, Features.Wrappers.Player issuer, string issuerName)
    {
        Player = player;
        NativeDuration = duration;
        Reason = reason;
        Issuer = issuer;
        IssuerName = issuerName ?? issuer?.Nickname ?? "Server";
    }

    public Features.Wrappers.Player Player { get; }

    /// <summary>
    /// Gets the duration in the game version's unit (minutes up to v9, seconds from v10), capped to <see cref="int.MaxValue"/>.
    /// </summary>
    public int Duration => NativeDuration > int.MaxValue ? int.MaxValue : (int)NativeDuration;

    /// <summary>
    /// Gets the duration in the game version's unit (minutes up to v9, seconds from v10).
    /// </summary>
    public long NativeDuration { get; }

    /// <summary>
    /// Gets the ban length.
    /// </summary>
    public TimeSpan DurationSpan => Bans.FromNativeDuration(NativeDuration);

    public string Reason { get; }

    /// <summary>
    /// Gets the issuing player, or <see langword="null"/> for the server console or when the version does not say.
    /// </summary>
    public Features.Wrappers.Player Issuer { get; }

    /// <summary>
    /// Gets the issuer name as the game stores it (v5-v6 always "Server").
    /// </summary>
    public string IssuerName { get; }
}
