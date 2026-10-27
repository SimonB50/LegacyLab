namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerChangingItemEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public Enums.ItemType OldItemType { get; }

    public Enums.ItemType NewItemType { get; }

    public Features.Wrappers.Item NewItem { get; }

    public bool IsAllowed { get; set; } = true;

    public PlayerChangingItemEventArgs(Features.Wrappers.Player player, Enums.ItemType oldItemType, Enums.ItemType newItemType, Features.Wrappers.Item newItem)
    {
        Player = player;
        OldItemType = oldItemType;
        NewItemType = newItemType;
        NewItem = newItem;
    }
}
