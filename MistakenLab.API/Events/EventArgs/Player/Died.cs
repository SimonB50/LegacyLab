using MistakenLab.API.Enums;

namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerDiedEventArgs
{
    public Features.Wrappers.Player Target { get; }

    public Features.Wrappers.Player Player => Target;

    public Features.Wrappers.Player Attacker { get; }

    public DamageType DamageType { get; }

    public PlayerDiedEventArgs(Features.Wrappers.Player target, Features.Wrappers.Player attacker, DamageType damageType)
    {
        Target = target;
        Attacker = attacker;
        DamageType = damageType ?? DamageType.None;
    }
}
