namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerShootingEventArgs
{
    public Features.Wrappers.Player Shooter { get; }

    public Features.Wrappers.Player Player => Shooter;

    public Features.Wrappers.Item Weapon { get; }

    public Enums.ItemType WeaponType => Weapon != null ? Weapon.Type : Enums.ItemType.None;

    public Features.Wrappers.Player Target { get; }

    public bool IsAllowed { get; set; } = true;

    public PlayerShootingEventArgs(Features.Wrappers.Player shooter, Features.Wrappers.Item weapon, Features.Wrappers.Player target = null)
    {
        Shooter = shooter;
        Weapon = weapon;
        Target = target;
    }
}
