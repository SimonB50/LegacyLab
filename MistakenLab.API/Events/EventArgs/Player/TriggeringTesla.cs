using System;

using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;
using TeslaGateWrapper = MistakenLab.API.Features.Wrappers.TeslaGate;

namespace MistakenLab.API.Events.EventArgs.Player;

public class TriggeringTeslaEventArgs : System.EventArgs
{
    public TriggeringTeslaEventArgs(PlayerWrapper player, TeslaGateWrapper teslaGate, bool isAllowed = true)
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        TeslaGate = teslaGate ?? throw new ArgumentNullException(nameof(teslaGate));
        IsAllowed = isAllowed;
    }

    public PlayerWrapper Player { get; }

    public TeslaGateWrapper TeslaGate { get; }

    public bool IsAllowed { get; set; }
}
