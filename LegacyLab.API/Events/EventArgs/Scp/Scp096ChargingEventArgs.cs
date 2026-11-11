using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-096 starts a charge. Available on v10+.
/// </summary>
/// <remarks>
/// Raised after the game's checks (enraged, charge cooldown). Cancelling prevents the charge.
/// </remarks>
public class Scp096ChargingEventArgs
{
    public Scp096ChargingEventArgs(PlayerWrapper scp096)
    {
        Scp096 = scp096;
    }

    /// <summary>
    /// Gets the SCP-096 player.
    /// </summary>
    public PlayerWrapper Scp096 { get; }

    public bool IsAllowed { get; set; } = true;
}
