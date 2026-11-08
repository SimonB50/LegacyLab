using MistakenLab.API.Enums;
using UnityEngine;

using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Scp914;

/// <summary>
/// Event arguments for when a player inside the Intake chamber is being processed by SCP-914.
/// </summary>
public class UpgradingPlayerEventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public Vector3 OutputPosition { get; set; }

    public bool UpgradeItems { get; set; }

    public bool HeldOnly { get; set; }

    public Scp914KnobSetting KnobSetting { get; set; }

    public bool IsAllowed { get; set; }

    public UpgradingPlayerEventArgs(
        PlayerWrapper player,
        Vector3 outputPosition,
        bool upgradeItems,
        bool heldOnly,
        Scp914KnobSetting knobSetting,
        bool isAllowed = true)
    {
        Player = player;
        OutputPosition = outputPosition;
        UpgradeItems = upgradeItems;
        HeldOnly = heldOnly;
        KnobSetting = knobSetting;
        IsAllowed = isAllowed;
    }
}
