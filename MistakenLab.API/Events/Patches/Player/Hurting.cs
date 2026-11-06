using HarmonyLib;

using MistakenLab.API.Enums;
using MistakenLab.API.Events.EventArgs.Player;

using UnityEngine;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
using UnityEngine.Networking;
#else
using Mirror;
#endif

using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
[HarmonyPatch(typeof(global::PlayerStats), nameof(global::PlayerStats.HurtPlayer))]
public static class HurtPlayerPatch
{
    public struct HurtState
    {
        public bool Executed;
        public bool WasAlive;
        public PlayerWrapper Target;
        public PlayerWrapper Attacker;
        public float Amount;
        public DamageType DamageType;
    }

#if SERVER_IS_5 || SERVER_IS_6
    [HarmonyPrefix]
    public static bool Prefix(
        global::PlayerStats __instance,
        [HarmonyArgument(0)] ref global::PlayerStats.HitInfo info,
        [HarmonyArgument(1)] GameObject go,
        out HurtState __state)
#else
    [HarmonyPrefix]
    public static bool Prefix(
        global::PlayerStats __instance,
        [HarmonyArgument(0)] ref global::PlayerStats.HitInfo info,
        [HarmonyArgument(1)] GameObject go,
        ref bool __result,
        out HurtState __state)
#endif
    {
        __state = default;

        if (!NetworkServer.active || go == null)
        {
            return true;
        }

        PlayerWrapper target = PlayerWrapper.Get(go);
        if (target == null)
        {
            return true;
        }

        if (target.IsGodModeEnabled)
        {
#if !SERVER_IS_5 && !SERVER_IS_6
            __result = false;
#endif
            return false;
        }

#if SERVER_IS_5
        PlayerWrapper attacker = __instance != null ? PlayerWrapper.Get(__instance.gameObject) : null;
#else
        GameObject attackerGo = info.GetPlayerObject();
        PlayerWrapper attacker = attackerGo != null
            ? PlayerWrapper.Get(attackerGo)
            : (__instance != null ? PlayerWrapper.Get(__instance.gameObject) : null);
#endif

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        float amount = Mathf.Abs(info.amount);
#elif SERVER_IS_9
        float amount = Mathf.Abs(info.Amount);
#elif SERVER_IS_10
        float amount = info.Amount < 0f ? 999999f : info.Amount;
#endif

        DamageType damageType = DamageType.FromHitInfo(info);

        var hurtingEv = new PlayerHurtingEventArgs(target, attacker, amount, damageType);
        PlayerEvents.OnPlayerHurting(hurtingEv);

        if (!hurtingEv.IsAllowed)
        {
#if !SERVER_IS_5 && !SERVER_IS_6
            __result = false;
#endif
            return false;
        }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        info.amount = hurtingEv.Amount;
#elif SERVER_IS_9 || SERVER_IS_10
        info.Amount = hurtingEv.Amount;
#endif

#if SERVER_IS_10
        float totalHp = target.Health + (target.PlayerStats != null ? target.PlayerStats.unsyncedArtificialHealth : 0f);
        bool willDie = target.IsAlive && (totalHp - hurtingEv.Amount < 1f);
#else
        bool willDie = target.IsAlive && (target.Health - Mathf.CeilToInt(Mathf.Abs(hurtingEv.Amount)) < 1f);
#endif

        if (willDie)
        {
            var dyingEv = new PlayerDyingEventArgs(target, attacker, damageType);
            PlayerEvents.OnPlayerDying(dyingEv);

            if (!dyingEv.IsAllowed)
            {
#if !SERVER_IS_5 && !SERVER_IS_6
                __result = false;
#endif
                return false;
            }
        }

        __state = new HurtState
        {
            Executed = true,
            WasAlive = target.IsAlive,
            Target = target,
            Attacker = attacker,
            Amount = hurtingEv.Amount,
            DamageType = damageType,
        };

        return true;
    }

    [HarmonyPostfix]
    public static void Postfix(HurtState __state)
    {
        if (!__state.Executed || __state.Target == null)
        {
            return;
        }

        PlayerEvents.OnPlayerHurt(new PlayerHurtEventArgs(__state.Target, __state.Attacker, __state.Amount, __state.DamageType));

        if (__state.WasAlive && !__state.Target.IsAlive)
        {
            PlayerEvents.OnPlayerDied(new PlayerDiedEventArgs(__state.Target, __state.Attacker, __state.DamageType));
        }
    }
}
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch(typeof(PlayerStatsSystem.PlayerStats), nameof(PlayerStatsSystem.PlayerStats.DealDamage))]
public static class DealDamagePatch
{
    public struct HurtState
    {
        public bool Executed;
        public PlayerWrapper Target;
        public PlayerWrapper Attacker;
        public float Amount;
        public DamageType DamageType;
    }

    [HarmonyPrefix]
    public static bool Prefix(
        PlayerStatsSystem.PlayerStats __instance,
        PlayerStatsSystem.DamageHandlerBase handler,
        ref bool __result,
        out HurtState __state)
    {
        __state = default;

        if (!NetworkServer.active || __instance == null || __instance._hub == null || handler == null)
        {
            return true;
        }

        PlayerWrapper target = PlayerWrapper.Get(__instance._hub);
        if (target == null || !target.IsAlive || target.IsGodModeEnabled)
        {
            return true;
        }

        PlayerWrapper attacker = handler is PlayerStatsSystem.AttackerDamageHandler attackerHandler && attackerHandler.Attacker.Hub != null
            ? PlayerWrapper.Get(attackerHandler.Attacker.Hub)
            : null;

        float amount = handler is PlayerStatsSystem.StandardDamageHandler standardHandler
            ? standardHandler.Damage
            : -1f;

        DamageType damageType = DamageType.FromHandler(handler);

        var hurtingEv = new PlayerHurtingEventArgs(target, attacker, amount, damageType);
        PlayerEvents.OnPlayerHurting(hurtingEv);

        if (!hurtingEv.IsAllowed)
        {
            __result = false;
            return false;
        }

        if (handler is PlayerStatsSystem.StandardDamageHandler modHandler &&
            Mathf.Abs(modHandler.Damage - hurtingEv.Amount) > 0.001f)
        {
            modHandler.Damage = hurtingEv.Amount;
        }

        __state = new HurtState
        {
            Executed = true,
            Target = target,
            Attacker = attacker,
            Amount = hurtingEv.Amount,
            DamageType = damageType,
        };

        return true;
    }

    [HarmonyPostfix]
    public static void Postfix(bool __result, HurtState __state)
    {
        if (!__state.Executed || !__result || __state.Target == null)
        {
            return;
        }

        PlayerEvents.OnPlayerHurt(new PlayerHurtEventArgs(__state.Target, __state.Attacker, __state.Amount, __state.DamageType));
    }
}

[HarmonyPatch(typeof(PlayerStatsSystem.PlayerStats), "KillPlayer")]
public static class KillPlayerPatch
{
    public struct DeathState
    {
        public bool Executed;
        public PlayerWrapper Target;
        public PlayerWrapper Attacker;
        public DamageType DamageType;
    }

    [HarmonyPrefix]
    public static bool Prefix(
        PlayerStatsSystem.PlayerStats __instance,
        PlayerStatsSystem.DamageHandlerBase handler,
        out DeathState __state)
    {
        __state = default;

        if (!NetworkServer.active || __instance == null || __instance._hub == null)
        {
            return true;
        }

        PlayerWrapper target = PlayerWrapper.Get(__instance._hub);
        if (target == null)
        {
            return true;
        }

        PlayerWrapper attacker = handler is PlayerStatsSystem.AttackerDamageHandler attackerHandler && attackerHandler.Attacker.Hub != null
            ? PlayerWrapper.Get(attackerHandler.Attacker.Hub)
            : null;

        DamageType damageType = DamageType.FromHandler(handler);

        var dyingEv = new PlayerDyingEventArgs(target, attacker, damageType);
        PlayerEvents.OnPlayerDying(dyingEv);

        if (!dyingEv.IsAllowed)
        {
            PlayerStatsSystem.HealthStat healthStat = __instance.GetModule<PlayerStatsSystem.HealthStat>();
            if (healthStat != null && healthStat.CurValue <= 0f)
            {
                healthStat.CurValue = 1f;
            }

            return false;
        }

        __state = new DeathState
        {
            Executed = true,
            Target = target,
            Attacker = attacker,
            DamageType = damageType,
        };

        return true;
    }

    [HarmonyPostfix]
    public static void Postfix(DeathState __state)
    {
        if (!__state.Executed || __state.Target == null)
        {
            return;
        }

        PlayerEvents.OnPlayerDied(new PlayerDiedEventArgs(__state.Target, __state.Attacker, __state.DamageType));
    }
}
#endif
