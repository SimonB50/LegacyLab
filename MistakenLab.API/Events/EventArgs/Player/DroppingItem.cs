namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerDroppingItemEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public Features.Wrappers.Item Item { get; }

    public Enums.ItemType ItemType => Item != null ? Item.Type : Enums.ItemType.None;

    public bool IsAllowed { get; set; } = true;

    public PlayerDroppingItemEventArgs(Features.Wrappers.Player player, Features.Wrappers.Item item)
    {
        Player = player;
        Item = item;
    }
}
