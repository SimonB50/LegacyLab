namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerPickingUpItemEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public Features.Wrappers.Pickup Pickup { get; }

    public Enums.ItemType ItemType => Pickup != null ? Pickup.Type : Enums.ItemType.None;

    public bool IsAllowed { get; set; } = true;

    public PlayerPickingUpItemEventArgs(Features.Wrappers.Player player, Features.Wrappers.Pickup pickup)
    {
        Player = player;
        Pickup = pickup;
    }
}
