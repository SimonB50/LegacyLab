namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerThrowingItemEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public Features.Wrappers.Item Item { get; }

    public Features.Wrappers.Item Grenade => Item;

    public Enums.ItemType ItemType => Item != null ? Item.Type : Enums.ItemType.None;

    public bool IsFullForce { get; set; }

    public bool IsAllowed { get; set; } = true;

    public PlayerThrowingItemEventArgs(Features.Wrappers.Player player, Features.Wrappers.Item item, bool isFullForce)
    {
        Player = player;
        Item = item;
        IsFullForce = isFullForce;
    }
}
