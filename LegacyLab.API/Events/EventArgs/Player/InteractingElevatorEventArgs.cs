using System;

using ElevatorWrapper = LegacyLab.API.Features.Wrappers.Elevator;
using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Player;

public class InteractingElevatorEventArgs : System.EventArgs
{
    public InteractingElevatorEventArgs(PlayerWrapper player, ElevatorWrapper elevator, bool isAllowed = true)
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        Elevator = elevator ?? throw new ArgumentNullException(nameof(elevator));
        IsAllowed = isAllowed;
    }

    public PlayerWrapper Player { get; }

    public ElevatorWrapper Elevator { get; }

    public bool IsAllowed { get; set; }
}
