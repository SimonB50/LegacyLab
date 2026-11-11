using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-173 places a tantrum. Available on v11+.
/// </summary>
/// <remarks>
/// Raised after the game's checks (cooldown, not observed). Cancelling prevents the tantrum and its cooldown.
/// </remarks>
public class Scp173PlacingTantrumEventArgs
{
    public Scp173PlacingTantrumEventArgs(PlayerWrapper scp173)
    {
        Scp173 = scp173;
    }

    /// <summary>
    /// Gets the SCP-173 player.
    /// </summary>
    public PlayerWrapper Scp173 { get; }

    public bool IsAllowed { get; set; } = true;
}
