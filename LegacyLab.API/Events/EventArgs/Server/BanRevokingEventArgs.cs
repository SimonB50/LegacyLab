using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.API.Events.EventArgs.Server;

/// <summary>
/// A ban is about to be removed (Remote Admin <c>unban</c>, other plugins, <see cref="Bans"/>). Not raised when the
/// game drops expired bans or replaces a ban that is being updated.
/// </summary>
public class BanRevokingEventArgs
{
    public BanRevokingEventArgs(string id, BanKind kind)
    {
        Id = id;
        Kind = kind;
    }

    public BanKind Kind { get; }

    /// <summary>
    /// Gets the user id or IP address to unban.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the current ban of <see cref="Id"/>, or <see langword="null"/> if it has none.
    /// </summary>
    public BanEntry Ban => Bans.GetBan(Id, Kind);

    public bool IsAllowed { get; set; } = true;
}
