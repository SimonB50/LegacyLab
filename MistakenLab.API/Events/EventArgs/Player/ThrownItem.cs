namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerThrownItemEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public Features.Wrappers.Item Item { get; }

    public Features.Wrappers.Item Grenade => Item;

    public Enums.ItemType ItemType => Item != null ? Item.Type : Enums.ItemType.None;

    public PlayerThrownItemEventArgs(Features.Wrappers.Player player, Features.Wrappers.Item item)
    {
        Player = player;
        Item = item;
    }
}
