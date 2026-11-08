using MistakenLab.API.Enums;
using UnityEngine;

using PickupWrapper = MistakenLab.API.Features.Wrappers.Pickup;

namespace MistakenLab.API.Events.EventArgs.Scp914;

/// <summary>
/// Event arguments for when an individual item pickup on the ground is being upgraded by SCP-914.
/// </summary>
public class UpgradingPickupEventArgs : System.EventArgs
{
    private Enums.ItemType outputItemType;

    public PickupWrapper Pickup { get; }

    public Vector3 OutputPosition { get; set; }

    public Scp914KnobSetting KnobSetting { get; set; }

    public Enums.ItemType OutputItemType
    {
        get
        {
            return outputItemType;
        }

        set
        {
            outputItemType = value;
            IsOutputOverridden = true;
        }
    }

    public bool IsOutputOverridden { get; private set; }

    public bool IsAllowed { get; set; }

    public UpgradingPickupEventArgs(
        PickupWrapper pickup,
        Vector3 outputPosition,
        Scp914KnobSetting knobSetting,
        Enums.ItemType defaultOutputItemType,
        bool isAllowed = true)
    {
        Pickup = pickup;
        OutputPosition = outputPosition;
        KnobSetting = knobSetting;
        outputItemType = defaultOutputItemType;
        IsAllowed = isAllowed;
    }
}
