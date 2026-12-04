namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// The game checks whether a connecting client may use a reserved slot (v7+). On v7-v8 this happens only when the
/// server is full, by IP; on v9+ during pre-authentication, by user id. There is no player object yet.
/// </summary>
public class PlayerCheckingReservedSlotEventArgs
{
    public PlayerCheckingReservedSlotEventArgs(string userId, string ipAddress, bool hasReservedSlot, bool bypassLimit)
    {
        UserId = userId;
        IpAddress = ipAddress;
        HasReservedSlot = hasReservedSlot;
        BypassLimit = bypassLimit;
    }

    /// <summary>
    /// Gets the user id (v9+), or <see langword="null"/>.
    /// </summary>
    public string UserId { get; }

    /// <summary>
    /// Gets the IP address (v7-v8), or <see langword="null"/>.
    /// </summary>
    public string IpAddress { get; }

    /// <summary>
    /// Gets or sets a value indicating whether the client gets a reserved slot.
    /// </summary>
    public bool HasReservedSlot { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the client may join even when the reserved slots are full too (v12+).
    /// </summary>
    public bool BypassLimit { get; set; }
}
