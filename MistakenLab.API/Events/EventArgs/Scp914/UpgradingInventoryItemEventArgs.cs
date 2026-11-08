using MistakenLab.API.Enums;

using ItemWrapper = MistakenLab.API.Features.Wrappers.Item;
using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Scp914;

/// <summary>
/// Event arguments for when an item inside a player's inventory is being upgraded by SCP-914.
/// </summary>
public class UpgradingInventoryItemEventArgs : System.EventArgs
{
    private Enums.ItemType outputItemType;

    public PlayerWrapper Player { get; }

    public ItemWrapper Item { get; }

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

    public UpgradingInventoryItemEventArgs(
        PlayerWrapper player,
        ItemWrapper item,
        Scp914KnobSetting knobSetting,
        Enums.ItemType defaultOutputItemType,
        bool isAllowed = true)
    {
        Player = player;
        Item = item;
        KnobSetting = knobSetting;
        outputItemType = defaultOutputItemType;
        IsAllowed = isAllowed;
    }
}
