using MistakenLab.API.Enums;

namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerDyingEventArgs
{
    public Features.Wrappers.Player Target { get; }

    public Features.Wrappers.Player Player => Target;

    public Features.Wrappers.Player Attacker { get; }

    public DamageType DamageType { get; }

    public bool IsAllowed { get; set; } = true;

    public PlayerDyingEventArgs(Features.Wrappers.Player target, Features.Wrappers.Player attacker, DamageType damageType)
    {
        Target = target;
        Attacker = attacker;
        DamageType = damageType ?? DamageType.None;
    }
}
