using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.API.Events.EventArgs.Server;

/// <summary>
/// A ban record was written to the game's ban files.
/// </summary>
public class BanIssuedEventArgs
{
    public BanIssuedEventArgs(BanEntry ban)
    {
        Ban = ban;
    }

    public BanEntry Ban { get; }

    public BanKind Kind => Ban.Kind;

    public string Id => Ban.Id;
}
