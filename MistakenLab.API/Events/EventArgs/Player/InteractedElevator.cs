using System;

using ElevatorWrapper = MistakenLab.API.Features.Wrappers.Elevator;
using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Player;

public class InteractedElevatorEventArgs : System.EventArgs
{
    public InteractedElevatorEventArgs(PlayerWrapper player, ElevatorWrapper elevator)
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        Elevator = elevator ?? throw new ArgumentNullException(nameof(elevator));
    }

    public PlayerWrapper Player { get; }

    public ElevatorWrapper Elevator { get; }
}
