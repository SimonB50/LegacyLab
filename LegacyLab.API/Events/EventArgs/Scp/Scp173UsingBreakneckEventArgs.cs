using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-173 activates Breakneck Speeds. Available on v11+.
/// </summary>
/// <remarks>
/// Raised after the cooldown check. Cancelling keeps the ability off. Deactivating is not reported.
/// </remarks>
public class Scp173UsingBreakneckEventArgs
{
    public Scp173UsingBreakneckEventArgs(PlayerWrapper scp173)
    {
        Scp173 = scp173;
    }

    /// <summary>
    /// Gets the SCP-173 player.
    /// </summary>
    public PlayerWrapper Scp173 { get; }

    public bool IsAllowed { get; set; } = true;
}
