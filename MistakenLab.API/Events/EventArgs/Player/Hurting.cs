using MistakenLab.API.Enums;

namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerHurtingEventArgs
{
    public Features.Wrappers.Player Target { get; }

    public Features.Wrappers.Player Player => Target;

    public Features.Wrappers.Player Attacker { get; }

    public float Amount { get; set; }

    public DamageType DamageType { get; }

    public bool IsAllowed { get; set; } = true;

    public PlayerHurtingEventArgs(Features.Wrappers.Player target, Features.Wrappers.Player attacker, float amount, DamageType damageType)
    {
        Target = target;
        Attacker = attacker;
        Amount = amount;
        DamageType = damageType ?? DamageType.None;
    }
}
