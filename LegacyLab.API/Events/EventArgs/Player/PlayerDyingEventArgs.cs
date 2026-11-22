using LegacyLab.API.Enums;

#if SERVER_GE_11 || SERVER_GE_12 || SERVER_GE_13
using PlayerStatsSystem;
#endif

namespace LegacyLab.API.Events.EventArgs.Player;

public class PlayerDyingEventArgs
{
    public Features.Wrappers.Player Target { get; }

    public Features.Wrappers.Player Player => Target;

    public Features.Wrappers.Player Attacker { get; }

    public DamageType DamageType { get; }

#if SERVER_GE_11 || SERVER_GE_12 || SERVER_GE_13
    public DamageHandlerBase DamageHandler { get; }
#endif

    public bool IsAllowed { get; set; } = true;

#if SERVER_GE_11 || SERVER_GE_12 || SERVER_GE_13
    public PlayerDyingEventArgs(Features.Wrappers.Player target, Features.Wrappers.Player attacker, DamageType damageType, DamageHandlerBase damageHandler)
    {
        Target = target;
        Attacker = attacker;
        DamageType = damageType ?? DamageType.None;
        DamageHandler = damageHandler;
    }
#else
    public PlayerDyingEventArgs(Features.Wrappers.Player target, Features.Wrappers.Player attacker, DamageType damageType)
    {
        Target = target;
        Attacker = attacker;
        DamageType = damageType ?? DamageType.None;
    }
#endif
}
