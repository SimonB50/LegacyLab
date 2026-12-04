using System;
using System.Linq;

using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.API.Events.EventArgs.Server;

/// <summary>
/// A ban record is about to be written to the game's ban files. Raised for every record: a player ban writes one for
/// the user id, one for the second user id (if any) and one for the IP (with <c>ip_banning</c>). Covers Remote Admin
/// bans, offline bans (<c>oban</c>, v10+), bans from other plugins and <see cref="Bans"/>. Updating an existing ban
/// raises it once. Bans issued from inside a handler of this event do not raise it again.
/// </summary>
public class BanIssuingEventArgs
{
    public BanIssuingEventArgs(BanDetails details, BanKind kind)
    {
        Details = details;
        Kind = kind;
    }

    public BanKind Kind { get; }

    /// <summary>
    /// Gets the banned user id or IP address.
    /// </summary>
    public string Id => Details.Id;

    /// <summary>
    /// Gets the nickname stored with the ban.
    /// </summary>
    public string Nickname => Details.OriginalName;

    /// <summary>
    /// Gets or sets the ban reason.
    /// </summary>
    public string Reason
    {
        get => Details.Reason;
        set => Details.Reason = Bans.Sanitize(value);
    }

    /// <summary>
    /// Gets the issuer name stored with the ban.
    /// </summary>
    public string Issuer => Details.Issuer;

    /// <summary>
    /// Gets when the ban was issued (UTC).
    /// </summary>
    public DateTime IssuedAt => Bans.FromTicks(Details.IssuanceTime);

    /// <summary>
    /// Gets or sets when the ban expires (UTC).
    /// </summary>
    public DateTime ExpiresAt
    {
        get => Bans.FromTicks(Details.Expires);
        set => Details.Expires = value.Kind == DateTimeKind.Local ? value.ToUniversalTime().Ticks : value.Ticks;
    }

    /// <summary>
    /// Gets or sets the ban length, counted from <see cref="IssuedAt"/>.
    /// </summary>
    public TimeSpan Duration
    {
        get => ExpiresAt - IssuedAt;
        set => ExpiresAt = value >= DateTime.MaxValue - IssuedAt ? DateTime.MaxValue : IssuedAt.Add(value);
    }

    /// <summary>
    /// Gets the online player this ban applies to, if any.
    /// </summary>
    public Features.Wrappers.Player Player => Kind == BanKind.UserId
        ? Features.Wrappers.Player.List.FirstOrDefault(p => Bans.SameUserId(p.UserId, Id))
        : Features.Wrappers.Player.List.FirstOrDefault(p => Bans.SameIp(p.IpAddress, Id));

    /// <summary>
    /// Gets the game's ban record, written as it is when the event ends.
    /// </summary>
    public BanDetails Details { get; }

    /// <summary>
    /// Gets or sets a value indicating whether the ban is written. Cancelling does not stop the game from
    /// disconnecting a banned player who is online; cancel <c>PlayerBanning</c> for that.
    /// </summary>
    public bool IsAllowed { get; set; } = true;
}
