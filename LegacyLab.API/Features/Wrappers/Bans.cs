using System;
using System.Collections.Generic;
using System.Linq;

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// The kind of identifier a ban applies to.
/// </summary>
public enum BanKind
{
    /// <summary>
    /// A user id (<c>76561198000000000@steam</c>, <c>1234@discord</c>, ...; a bare SteamID64 on v5-v8).
    /// </summary>
    UserId,

    /// <summary>
    /// An IP address.
    /// </summary>
    Ip,
}

/// <summary>
/// One entry of the game's ban files (<c>UserIdBans.txt</c> / <c>IpBans.txt</c>).
/// </summary>
public sealed class BanEntry
{
    internal BanEntry(BanDetails details, BanKind kind)
    {
        Details = details;
        Kind = kind;
    }

    /// <summary>
    /// Gets what the ban applies to.
    /// </summary>
    public BanKind Kind { get; }

    /// <summary>
    /// Gets the banned user id or IP address.
    /// </summary>
    public string Id => Details.Id;

    /// <summary>
    /// Gets the nickname the player had when banned.
    /// </summary>
    public string Nickname => Details.OriginalName;

    /// <summary>
    /// Gets the ban reason.
    /// </summary>
    public string Reason => Details.Reason;

    /// <summary>
    /// Gets the name of whoever issued the ban.
    /// </summary>
    public string Issuer => Details.Issuer;

    /// <summary>
    /// Gets when the ban was issued (UTC).
    /// </summary>
    public DateTime IssuedAt => Bans.FromTicks(Details.IssuanceTime);

    /// <summary>
    /// Gets when the ban expires (UTC).
    /// </summary>
    public DateTime ExpiresAt => Bans.FromTicks(Details.Expires);

    /// <summary>
    /// Gets the full length of the ban.
    /// </summary>
    public TimeSpan Duration => ExpiresAt - IssuedAt;

    /// <summary>
    /// Gets the time left until the ban expires (<see cref="TimeSpan.Zero"/> once expired).
    /// </summary>
    public TimeSpan Remaining
    {
        get
        {
            TimeSpan left = ExpiresAt - DateTime.UtcNow;
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the ban has expired.
    /// </summary>
    public bool IsExpired => Remaining == TimeSpan.Zero;

    /// <summary>
    /// Gets the game's ban record.
    /// </summary>
    public BanDetails Details { get; }

    /// <inheritdoc/>
    public override string ToString() => $"{Kind} {Id} ({Nickname}) until {ExpiresAt:u}: {Reason} [by {Issuer}]";
}

/// <summary>
/// One ban API over the game's ban files, on every game version. Works without the player on the server.
/// </summary>
/// <remarks>
/// <para>
/// Bans are stored by the game itself (<c>BanHandler</c>), so the game, its Remote Admin commands and other plugins
/// see them. Banning an id or IP disconnects matching players who are online.
/// </para>
/// <para>
/// User ids are normalized for the running version: v9+ store <c>...@steam</c>, v5-v8 store a bare SteamID64, and
/// either form is accepted everywhere.
/// </para>
/// </remarks>
public static class Bans
{
    /// <summary>
    /// Bans a player who is on the server, through the game's own ban flow (user id, and IP when <c>ip_banning</c>
    /// is enabled; raises <c>PlayerBanning</c>/<c>PlayerBanned</c>) and disconnects them.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="duration">The ban length; must be positive.</param>
    /// <param name="reason">The reason shown to the player.</param>
    /// <param name="issuer">The issuing player, or <see langword="null"/> for the server.</param>
    /// <returns><see langword="true"/> if the game accepted the ban.</returns>
    public static bool Ban(Player player, TimeSpan duration, string reason, Player issuer = null)
    {
        if (player == null || player.IsHost || duration <= TimeSpan.Zero)
            return false;

        return player.Ban(reason, duration, issuer);
    }

    /// <summary>
    /// Bans a user id; the player does not need to be on the server. Online players with this id are disconnected.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="duration">The ban length; must be positive.</param>
    /// <param name="reason">The reason.</param>
    /// <param name="issuer">The issuer name stored with the ban.</param>
    /// <param name="nickname">The nickname stored with the ban; looked up from online players when omitted.</param>
    /// <returns><see langword="true"/> if the ban was written.</returns>
    public static bool BanUserId(string userId, TimeSpan duration, string reason, string issuer = "Server", string nickname = null)
    {
        userId = NormalizeId(userId, BanKind.UserId);
        if (userId.Length == 0 || duration <= TimeSpan.Zero)
            return false;

        List<Player> online = Player.List.Where(p => !p.IsHost && SameUserId(p.UserId, userId)).ToList();
        if (!Issue(userId, BanKind.UserId, duration, reason, issuer, nickname ?? online.Select(p => p.Nickname).FirstOrDefault()))
            return false;

        Disconnect(online, reason);
        return true;
    }

    /// <summary>
    /// Bans an IP address; nobody needs to be on the server. Online players from this address are disconnected.
    /// </summary>
    /// <param name="ip">The IP address.</param>
    /// <param name="duration">The ban length; must be positive.</param>
    /// <param name="reason">The reason.</param>
    /// <param name="issuer">The issuer name stored with the ban.</param>
    /// <param name="nickname">The nickname stored with the ban; looked up from online players when omitted.</param>
    /// <returns><see langword="true"/> if the ban was written.</returns>
    public static bool BanIp(string ip, TimeSpan duration, string reason, string issuer = "Server", string nickname = null)
    {
        ip = NormalizeId(ip, BanKind.Ip);
        if (ip.Length == 0 || duration <= TimeSpan.Zero)
            return false;

        List<Player> online = Player.List.Where(p => !p.IsHost && SameIp(p.IpAddress, ip)).ToList();
        if (!Issue(ip, BanKind.Ip, duration, reason, issuer, nickname ?? online.Select(p => p.Nickname).FirstOrDefault()))
            return false;

        Disconnect(online, reason);
        return true;
    }

    /// <summary>
    /// Removes the ban of a user id.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns><see langword="true"/> if a ban existed and is gone.</returns>
    public static bool UnbanUserId(string userId) => Revoke(NormalizeId(userId, BanKind.UserId), BanKind.UserId);

    /// <summary>
    /// Removes the ban of an IP address.
    /// </summary>
    /// <param name="ip">The IP address.</param>
    /// <returns><see langword="true"/> if a ban existed and is gone.</returns>
    public static bool UnbanIp(string ip)
    {
        ip = NormalizeId(ip, BanKind.Ip);
        bool removed = false;
        foreach (string variant in IpVariants(ip))
            removed |= Revoke(variant, BanKind.Ip);

        return removed;
    }

    /// <summary>
    /// Determines whether a user id has an active ban.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns><see langword="true"/> if banned.</returns>
    public static bool IsBanned(string userId) => GetBan(userId, BanKind.UserId) != null;

    /// <summary>
    /// Determines whether an IP address has an active ban.
    /// </summary>
    /// <param name="ip">The IP address.</param>
    /// <returns><see langword="true"/> if banned.</returns>
    public static bool IsIpBanned(string ip) => GetBan(ip, BanKind.Ip) != null;

    /// <summary>
    /// Determines whether a player's user id or IP address has an active ban.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns><see langword="true"/> if banned.</returns>
    public static bool IsBanned(Player player) =>
        player != null && (IsBanned(player.UserId) || IsIpBanned(player.IpAddress));

    /// <summary>
    /// Gets the active ban of a user id or IP address.
    /// </summary>
    /// <param name="id">The user id or IP address.</param>
    /// <param name="kind">What <paramref name="id"/> is.</param>
    /// <returns>The ban, or <see langword="null"/> if there is no active ban.</returns>
    public static BanEntry GetBan(string id, BanKind kind)
    {
        id = NormalizeId(id, kind);
        if (id.Length == 0)
            return null;

        IEnumerable<string> variants = kind == BanKind.Ip ? IpVariants(id) : new[] { id };
        return GetBans(kind).FirstOrDefault(b => variants.Contains(b.Id));
    }

    /// <summary>
    /// Gets every active ban of one kind.
    /// </summary>
    /// <param name="kind">The ban kind.</param>
    /// <returns>The bans; expired entries are left out.</returns>
    public static List<BanEntry> GetBans(BanKind kind)
    {
        List<BanEntry> result = new();
        List<BanDetails> bans;
        try
        {
#if SERVER_LE_7
            bans = BanHandler.GetBans(Selector(kind));
#else
            bans = BanHandler.GetBans(Type(kind));
#endif
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[Bans] Failed to read {kind} bans: {e.Message}");
            return result;
        }

        foreach (BanDetails details in bans)
        {
            if (details == null || string.IsNullOrEmpty(details.Id))
                continue;

            BanEntry entry = new(details, kind);
            if (!entry.IsExpired)
                result.Add(entry);
        }

        return result;
    }

    /// <summary>
    /// Gets every active ban, user id bans first.
    /// </summary>
    /// <returns>The bans.</returns>
    public static List<BanEntry> GetAllBans()
    {
        List<BanEntry> result = GetBans(BanKind.UserId);
        result.AddRange(GetBans(BanKind.Ip));
        return result;
    }

    /// <summary>
    /// Converts a ban length to the unit the running game version uses for <c>BanPlayer.BanUser</c> (minutes up to
    /// v9, seconds from v10), rounding up.
    /// </summary>
    /// <param name="duration">The ban length.</param>
    /// <returns>The native duration; at least 1 for a positive length, 0 otherwise.</returns>
    public static long ToNativeDuration(TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
            return 0;

#if SERVER_LE_9
        double units = Math.Ceiling(duration.TotalMinutes);
#else
        double units = Math.Ceiling(duration.TotalSeconds);
#endif
#if SERVER_LE_10
        return units >= int.MaxValue ? int.MaxValue : (long)units;
#else
        // v11+ converts to uint for the expiry time.
        return units >= uint.MaxValue ? uint.MaxValue : (long)units;
#endif
    }

    /// <summary>
    /// Converts a <c>BanPlayer.BanUser</c> duration of the running game version to a <see cref="TimeSpan"/>.
    /// </summary>
    /// <param name="duration">The native duration (minutes up to v9, seconds from v10).</param>
    /// <returns>The ban length.</returns>
    public static TimeSpan FromNativeDuration(long duration)
    {
        if (duration <= 0)
            return TimeSpan.Zero;

#if SERVER_LE_9
        return duration >= TimeSpan.MaxValue.TotalMinutes ? TimeSpan.MaxValue : TimeSpan.FromMinutes(duration);
#else
        return duration >= TimeSpan.MaxValue.TotalSeconds ? TimeSpan.MaxValue : TimeSpan.FromSeconds(duration);
#endif
    }

    /// <summary>
    /// Normalizes a user id or IP address the way the running game version stores it.
    /// </summary>
    /// <param name="id">The id.</param>
    /// <param name="kind">What <paramref name="id"/> is.</param>
    /// <returns>The normalized id, or an empty string.</returns>
    public static string NormalizeId(string id, BanKind kind)
    {
        if (string.IsNullOrEmpty(id))
            return string.Empty;

        id = Sanitize(id.Trim());
        if (kind == BanKind.Ip)
            return id;

#if SERVER_LE_8
        const string suffix = "@steam";
        return id.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) ? id.Substring(0, id.Length - suffix.Length) : id;
#else
        return Permissions.NormalizeUserId(id);
#endif
    }

    /// <summary>
    /// Makes a value safe for the game's ban files, whose records are one line of <c>;</c>-separated fields.
    /// </summary>
    internal static string Sanitize(string value) =>
        string.IsNullOrEmpty(value) ? string.Empty : value.Replace(";", ":").Replace("\r", string.Empty).Replace("\n", " ");

    internal static DateTime FromTicks(long ticks)
    {
        if (ticks <= DateTime.MinValue.Ticks)
            return DateTime.MinValue;

        return ticks >= DateTime.MaxValue.Ticks ? DateTime.MaxValue : new DateTime(ticks, DateTimeKind.Utc);
    }

    internal static long ExpiryTicks(TimeSpan duration)
    {
        DateTime now = DateTime.UtcNow;
        return duration >= DateTime.MaxValue - now ? DateTime.MaxValue.Ticks : now.Add(duration).Ticks;
    }

    internal static bool SameUserId(string a, string b) =>
        !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b) &&
        string.Equals(Permissions.NormalizeUserId(a), Permissions.NormalizeUserId(b), StringComparison.OrdinalIgnoreCase);

    internal static bool SameIp(string a, string b) =>
        !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b) && IpVariants(a).Contains(b.Trim());

#if SERVER_LE_7
    internal static int Selector(BanKind kind) => kind == BanKind.Ip ? 1 : 0;

    internal static BanKind KindOf(int selector) => selector == 1 ? BanKind.Ip : BanKind.UserId;
#else
    internal static BanHandler.BanType Type(BanKind kind) =>
#if SERVER_IS_8
        kind == BanKind.Ip ? BanHandler.BanType.IP : BanHandler.BanType.Steam;
#else
        kind == BanKind.Ip ? BanHandler.BanType.IP : BanHandler.BanType.UserId;
#endif

    internal static BanKind KindOf(BanHandler.BanType type) => type == BanHandler.BanType.IP ? BanKind.Ip : BanKind.UserId;
#endif

    /// <summary>
    /// The same address with and without the IPv4-mapped IPv6 prefix, since the address format of connections
    /// differs between transports.
    /// </summary>
    private static IEnumerable<string> IpVariants(string ip)
    {
        const string mapped = "::ffff:";
        ip = ip.Trim();
        yield return ip;
        if (ip.StartsWith(mapped, StringComparison.OrdinalIgnoreCase))
            yield return ip.Substring(mapped.Length);
        else if (ip.IndexOf(':') < 0)
            yield return mapped + ip;
    }

    private static bool Issue(string id, BanKind kind, TimeSpan duration, string reason, string issuer, string nickname)
    {
        BanDetails details = new()
        {
            OriginalName = string.IsNullOrEmpty(nickname) ? "(no nick)" : Sanitize(nickname),
            Id = id,
            IssuanceTime = DateTime.UtcNow.Ticks,
            Expires = ExpiryTicks(duration),
            Reason = Sanitize(reason),
            Issuer = string.IsNullOrEmpty(issuer) ? "Server" : Sanitize(issuer),
        };

        try
        {
#if SERVER_LE_7
            return BanHandler.IssueBan(details, Selector(kind)) == "good";
#else
            return BanHandler.IssueBan(details, Type(kind));
#endif
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[Bans] Failed to ban {kind} {id}: {e.Message}");
            return false;
        }
    }

    private static bool Revoke(string id, BanKind kind)
    {
        if (id.Length == 0 || GetBans(kind).All(b => b.Id != id))
            return false;

        try
        {
#if SERVER_LE_7
            BanHandler.RemoveBan(id, Selector(kind));
#else
            BanHandler.RemoveBan(id, Type(kind));
#endif
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[Bans] Failed to unban {kind} {id}: {e.Message}");
            return false;
        }

        return GetBans(kind).All(b => b.Id != id);
    }

    private static void Disconnect(List<Player> players, string reason)
    {
        string message = string.IsNullOrEmpty(reason) ? "You have been banned." : "You have been banned. Reason: " + reason;
        foreach (Player player in players)
            player.Disconnect(message);
    }
}
