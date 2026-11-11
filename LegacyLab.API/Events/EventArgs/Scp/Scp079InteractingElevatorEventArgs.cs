using ElevatorWrapper = LegacyLab.API.Features.Wrappers.Elevator;
using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-079 sends an elevator. Available on v8+.
/// </summary>
/// <remarks>
/// Raised after SCP-079's energy check. Cancelling keeps the elevator in place and no energy is spent.
/// </remarks>
public class Scp079InteractingElevatorEventArgs
{
    public Scp079InteractingElevatorEventArgs(PlayerWrapper scp079, ElevatorWrapper elevator)
    {
        Scp079 = scp079;
        Elevator = elevator;
    }

    /// <summary>
    /// Gets the SCP-079 player.
    /// </summary>
    public PlayerWrapper Scp079 { get; }

    /// <summary>
    /// Gets the elevator.
    /// </summary>
    public ElevatorWrapper Elevator { get; }

    public bool IsAllowed { get; set; } = true;
}
