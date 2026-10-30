namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerReloadingWeaponEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public Features.Wrappers.Item Weapon { get; }

    public Enums.ItemType WeaponType => Weapon != null ? Weapon.Type : Enums.ItemType.None;

    public bool IsAllowed { get; set; } = true;

    public PlayerReloadingWeaponEventArgs(Features.Wrappers.Player player, Features.Wrappers.Item weapon)
    {
        Player = player;
        Weapon = weapon;
    }
}
