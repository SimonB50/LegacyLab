using System;

namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// A client passed the game's own pre-authentication checks (version, token, bans, whitelist, geoblocking, slots) and
/// is about to be let in (v9+). Reject it to refuse the connection with your own reason. There is no player object yet.
/// </summary>
public class PlayerPreAuthenticatingEventArgs
{
    public PlayerPreAuthenticatingEventArgs(string userId, string ipAddress, bool isAuthenticated, object request)
    {
        UserId = userId;
        IpAddress = ipAddress;
        IsAuthenticated = isAuthenticated;
        Request = request;
    }

    /// <summary>
    /// Gets the user id from the authentication token, or <see langword="null"/> when the server runs with
    /// <c>online_mode: false</c>.
    /// </summary>
    public string UserId { get; }

    /// <summary>
    /// Gets the IP address of the connection.
    /// </summary>
    public string IpAddress { get; }

    /// <summary>
    /// Gets a value indicating whether the client sent a verified authentication token (<see langword="false"/> with
    /// <c>online_mode: false</c>).
    /// </summary>
    public bool IsAuthenticated { get; }

    /// <summary>
    /// Gets the game's <c>LiteNetLib.ConnectionRequest</c>.
    /// </summary>
    public object Request { get; }

    /// <summary>
    /// Gets or sets a value indicating whether the connection is accepted.
    /// </summary>
    public bool IsAllowed { get; set; } = true;

    /// <summary>
    /// Gets or sets the reason shown to the client when the connection is rejected.
    /// </summary>
    public string RejectionReason { get; set; } = "Connection refused by the server.";

    /// <summary>
    /// Gets or sets the ban expiry (UTC) shown to the client. When set, the client shows the standard "banned" screen
    /// with <see cref="RejectionReason"/> instead of a custom message.
    /// </summary>
    public DateTime? BanExpiresAt { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the rejection is sent without waiting for the client to acknowledge
    /// it (LiteNetLib <c>RejectForce</c>).
    /// </summary>
    public bool IsForced { get; set; }

    /// <summary>
    /// Rejects the connection with a custom message.
    /// </summary>
    /// <param name="reason">The message shown to the client.</param>
    /// <param name="isForced">See <see cref="IsForced"/>.</param>
    public void Reject(string reason, bool isForced = false)
    {
        IsAllowed = false;
        RejectionReason = reason ?? string.Empty;
        BanExpiresAt = null;
        IsForced = isForced;
    }

    /// <summary>
    /// Rejects the connection with the client's "banned" screen.
    /// </summary>
    /// <param name="reason">The ban reason shown to the client.</param>
    /// <param name="expiresAt">When the ban expires (UTC).</param>
    /// <param name="isForced">See <see cref="IsForced"/>.</param>
    public void RejectBanned(string reason, DateTime expiresAt, bool isForced = false)
    {
        IsAllowed = false;
        RejectionReason = reason ?? string.Empty;
        BanExpiresAt = expiresAt;
        IsForced = isForced;
    }
}
