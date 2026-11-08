using System.Collections.Generic;

using MistakenLab.API.Enums;
using UnityEngine;

using PickupWrapper = MistakenLab.API.Features.Wrappers.Pickup;
using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Scp914;

/// <summary>
/// Event arguments for when SCP-914 is about to process all players and pickups in the Intake chamber.
/// </summary>
public class UpgradingScp914EventArgs : System.EventArgs
{
    public List<PlayerWrapper> Players { get; }

    public List<PickupWrapper> Pickups { get; }

    public Vector3 MoveVector { get; set; }

    public Scp914Mode Mode { get; set; }

    public Scp914KnobSetting KnobSetting { get; set; }

    public bool IsAllowed { get; set; }

    public UpgradingScp914EventArgs(
        List<PlayerWrapper> players,
        List<PickupWrapper> pickups,
        Vector3 moveVector,
        Scp914Mode mode,
        Scp914KnobSetting knobSetting,
        bool isAllowed = true)
    {
        Players = players;
        Pickups = pickups;
        MoveVector = moveVector;
        Mode = mode;
        KnobSetting = knobSetting;
        IsAllowed = isAllowed;
    }
}
