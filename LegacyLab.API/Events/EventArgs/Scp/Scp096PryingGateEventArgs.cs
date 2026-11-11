using DoorWrapper = LegacyLab.API.Features.Wrappers.Door;
using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-096 pries a gate open. Available on v10+.
/// </summary>
/// <remarks>
/// Raised after the game's checks (enraged / charging, the gate is closed and not locked against prying). Cancelling
/// keeps the gate closed.
/// </remarks>
public class Scp096PryingGateEventArgs
{
    public Scp096PryingGateEventArgs(PlayerWrapper scp096, DoorWrapper gate)
    {
        Scp096 = scp096;
        Gate = gate;
    }

    /// <summary>
    /// Gets the SCP-096 player.
    /// </summary>
    public PlayerWrapper Scp096 { get; }

    /// <summary>
    /// Gets the gate.
    /// </summary>
    public DoorWrapper Gate { get; }

    public bool IsAllowed { get; set; } = true;
}
