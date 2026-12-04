using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.API.Events.EventArgs.Server;

/// <summary>
/// A ban was removed.
/// </summary>
public class BanRevokedEventArgs
{
    public BanRevokedEventArgs(string id, BanKind kind)
    {
        Id = id;
        Kind = kind;
    }

    public BanKind Kind { get; }

    public string Id { get; }
}
