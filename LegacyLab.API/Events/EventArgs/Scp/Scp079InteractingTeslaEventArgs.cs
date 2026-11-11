using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;
using TeslaGateWrapper = LegacyLab.API.Features.Wrappers.TeslaGate;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-079 triggers a tesla gate. Available on v8+.
/// </summary>
/// <remarks>
/// Raised after the game's checks (enough energy, a tesla gate in the current room). Cancelling prevents the burst and
/// no energy is spent.
/// </remarks>
public class Scp079InteractingTeslaEventArgs
{
    public Scp079InteractingTeslaEventArgs(PlayerWrapper scp079, TeslaGateWrapper teslaGate)
    {
        Scp079 = scp079;
        TeslaGate = teslaGate;
    }

    /// <summary>
    /// Gets the SCP-079 player.
    /// </summary>
    public PlayerWrapper Scp079 { get; }

    /// <summary>
    /// Gets the tesla gate.
    /// </summary>
    public TeslaGateWrapper TeslaGate { get; }

    public bool IsAllowed { get; set; } = true;
}
