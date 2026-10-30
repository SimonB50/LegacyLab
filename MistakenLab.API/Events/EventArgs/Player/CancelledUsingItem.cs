namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerCancelledUsingItemEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public Features.Wrappers.Item Item { get; }

    public Enums.ItemType ItemType => Item != null ? Item.Type : Enums.ItemType.None;

    public PlayerCancelledUsingItemEventArgs(Features.Wrappers.Player player, Features.Wrappers.Item item)
    {
        Player = player;
        Item = item;
    }
}
