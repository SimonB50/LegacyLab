using System.Collections.Generic;
using System.Reflection;

using HarmonyLib;

using LegacyLab.API.Enums;
using LegacyLab.API.Events.EventArgs.Map;

using UnityEngine;

#if SERVER_LE_8
using UnityEngine.Networking;
#else
using Mirror;
#endif

#if SERVER_GE_11
using InventorySystem.Items.ThrowableProjectiles;
#endif

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Map;

internal static class ExplodingGrenadeEvents
{
    /// <returns>Whether the explosion may proceed.</returns>
    internal static bool Raise(PlayerWrapper thrower, Enums.RoleType throwerRole, Vector3 position, GrenadeType type)
    {
        var ev = new ExplodingGrenadeEventArgs(thrower, throwerRole ?? thrower?.RoleType, position, type);
        MapEvents.OnExplodingGrenade(ev);
        return ev.IsAllowed;
    }
}

#if SERVER_LE_6
// v5-v6: every client simulates the grenade (GrenadeManager.RpcThrowGrenade); the server only applies the damage in
// ShockGrenade.HurtPlayers, which is all that can be cancelled. v5 passes the thrower's class id instead of the player.
[HarmonyPatch(typeof(ShockGrenade), nameof(ShockGrenade.HurtPlayers))]
public static class ExplodingGrenadePatch
{
#if SERVER_IS_5
    public static bool Prefix(ShockGrenade __instance, int thrower) =>
        ExplodingGrenadeEvents.Raise(null, Enums.RoleType.Of(thrower), __instance.transform.position, GrenadeType.Frag);
#else
    public static bool Prefix(ShockGrenade __instance, GameObject thrower) =>
        ExplodingGrenadeEvents.Raise(PlayerWrapper.Get(thrower), null, __instance.transform.position, GrenadeType.Frag);
#endif
}
#elif SERVER_LE_8
// v7-v8: Grenade.Explode runs on every client; on the server it also calls ServersideExplosion (damage, doors,
// windows and chained grenades for frags; only a log line for flashes, which blind on the client).
[HarmonyPatch]
public static class ExplodingGrenadePatch
{
    public static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(FragGrenade), nameof(FragGrenade.ServersideExplosion));
        yield return AccessTools.Method(typeof(FlashGrenade), nameof(FlashGrenade.ServersideExplosion));
    }

    public static bool Prefix(Grenade __instance, GameObject thrower) =>
        ExplodingGrenadeEvents.Raise(
            PlayerWrapper.Get(thrower),
            null,
            __instance.transform.position,
            __instance is FlashGrenade ? GrenadeType.Flash : GrenadeType.Frag);
}
#elif SERVER_LE_10
// v9-v10: the grenade's fuse runs on the server (Grenade._Fuse) and calls ServersideExplosion; when it returns true the
// grenade object is destroyed. Flashes use EffectGrenade's override (v10 FlashGrenade adds server-side blinding and
// then calls it, so the event is raised once per grenade).
[HarmonyPatch]
public static class ExplodingGrenadePatch
{
    private static Grenades.Grenade _lastRaised;

    public static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Grenades.FragGrenade), nameof(Grenades.FragGrenade.ServersideExplosion));
        yield return AccessTools.Method(typeof(Grenades.EffectGrenade), nameof(Grenades.EffectGrenade.ServersideExplosion));
#if SERVER_IS_10
        yield return AccessTools.Method(typeof(Grenades.FlashGrenade), nameof(Grenades.FlashGrenade.ServersideExplosion));
#endif
    }

    public static bool Prefix(Grenades.Grenade __instance, ref bool __result)
    {
        if (!NetworkServer.active || __instance == null || ReferenceEquals(__instance, _lastRaised))
            return true;

        _lastRaised = __instance;
        bool allowed = ExplodingGrenadeEvents.Raise(
            PlayerWrapper.Get(__instance.throwerGameObject),
            null,
            __instance.transform.position,
            __instance is Grenades.FragGrenade ? GrenadeType.Frag : GrenadeType.Flash);
        if (allowed)
            return true;

        // The fuse only removes the grenade when the explosion reports success, so remove it here.
        __result = false;
        NetworkServer.Destroy(__instance.gameObject);
        return false;
    }
}
#elif SERVER_LE_12
// v11-v12: the server destroys the projectile when the fuse ends; EffectGrenade.OnDestroy then calls
// PlayExplosionEffects on the server (damage, doors, blinding) and on every client (visuals).
[HarmonyPatch]
public static class ExplodingGrenadePatch
{
    public static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(ExplosionGrenade), nameof(ExplosionGrenade.PlayExplosionEffects));
        yield return AccessTools.Method(typeof(FlashbangGrenade), nameof(FlashbangGrenade.PlayExplosionEffects));
    }

    public static bool Prefix(EffectGrenade __instance)
    {
        if (!NetworkServer.active || __instance == null)
            return true;

        return ExplodingGrenadeEvents.Raise(
            PlayerWrapper.Get(__instance.PreviousOwner.Hub),
            null,
            __instance.transform.position,
            __instance is FlashbangGrenade ? GrenadeType.Flash : GrenadeType.Frag);
    }
}
#else
// v13: ServerFuseEnd applies the explosion and spawns the visual effect from the server, then destroys the projectile.
[HarmonyPatch]
public static class ExplodingGrenadePatch
{
    public static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(ExplosionGrenade), nameof(ExplosionGrenade.ServerFuseEnd));
        yield return AccessTools.Method(typeof(FlashbangGrenade), nameof(FlashbangGrenade.ServerFuseEnd));
    }

    public static bool Prefix(TimeGrenade __instance)
    {
        if (!NetworkServer.active || __instance == null)
            return true;

        bool allowed = ExplodingGrenadeEvents.Raise(
            PlayerWrapper.Get(__instance.PreviousOwner.Hub),
            null,
            __instance.transform.position,
            __instance is FlashbangGrenade ? GrenadeType.Flash : GrenadeType.Frag);
        if (allowed)
            return true;

        __instance.DestroySelf();
        return false;
    }
}
#endif

#if SERVER_GE_11
/// <summary>
/// Raises PlayerFlashed for every player a flashbang is about to affect (FlashbangGrenade.ProcessPlayer).
/// </summary>
[HarmonyPatch(typeof(FlashbangGrenade), nameof(FlashbangGrenade.ProcessPlayer))]
public static class PlayerFlashedPatch
{
    public static bool Prefix(FlashbangGrenade __instance, ReferenceHub hub)
    {
        PlayerWrapper player = PlayerWrapper.Get(hub);
        if (player == null)
            return true;

        var ev = new EventArgs.Player.PlayerFlashedEventArgs(player, PlayerWrapper.Get(__instance.PreviousOwner.Hub));
        PlayerEvents.OnPlayerFlashed(ev);
        return ev.IsAllowed;
    }
}
#endif
