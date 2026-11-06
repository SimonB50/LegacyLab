using MistakenLab.API.Enums;

namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerHurtEventArgs
{
    public Features.Wrappers.Player Target { get; }

    public Features.Wrappers.Player Player => Target;

    public Features.Wrappers.Player Attacker { get; }

    public float Amount { get; }

    public DamageType DamageType { get; }

    public PlayerHurtEventArgs(Features.Wrappers.Player target, Features.Wrappers.Player attacker, float amount, DamageType damageType)
    {
        Target = target;
        Attacker = attacker;
        Amount = amount;
        DamageType = damageType ?? DamageType.None;
    }
}
