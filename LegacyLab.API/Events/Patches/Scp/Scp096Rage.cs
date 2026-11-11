using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Scp;

using UnityEngine;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Scp;

internal static class Scp096RageEvents
{
    /// <returns>Whether SCP-096 may enrage.</returns>
    internal static bool RaiseEnraging(PlayerWrapper scp096)
    {
        if (scp096 == null)
            return true;

        var ev = new Scp096EnragingEventArgs(scp096);
        ScpEvents.OnScp096Enraging(ev);
        return ev.IsAllowed;
    }

    internal static void RaiseRageEnded(PlayerWrapper scp096)
    {
        if (scp096 != null)
            ScpEvents.OnScp096RageEnded(new Scp096RageEndedEventArgs(scp096));
    }
}

#if SERVER_LE_9
// v5-v9: Scp096PlayerScript.IncreaseRage fills the rage meter while SCP-096 is looked at; when it is full the state
// becomes Panic and StartRage is invoked 5 seconds later. The event is raised for the call that fills the meter.
[HarmonyPatch(typeof(Scp096PlayerScript), nameof(Scp096PlayerScript.IncreaseRage))]
public static class Scp096EnragingPatch
{
    public static bool Prefix(Scp096PlayerScript __instance, float amount)
    {
        if (__instance == null || __instance.enraged != Scp096PlayerScript.RageState.NotEnraged)
            return true;

#if SERVER_LE_8
        if (Mathf.Clamp01(__instance.rageProgress + amount) < 1f)
            return true;
#else
        if (__instance._rageProgress + amount < __instance.rageCurve.Evaluate(Mathf.Min(PlayerManager.players.Count, 20)))
            return true;
#endif

        if (Scp096RageEvents.RaiseEnraging(PlayerWrapper.Get(__instance.gameObject)))
            return true;

#if SERVER_LE_8
        __instance.rageProgress = 0f;
#else
        __instance._rageProgress = 0f;
#endif
        return false;
    }
}

// DeductRage switches Enraged -> Cooldown when the rage meter is empty.
[HarmonyPatch(typeof(Scp096PlayerScript), nameof(Scp096PlayerScript.DeductRage))]
public static class Scp096RageEndedPatch
{
    public static void Prefix(Scp096PlayerScript __instance, out bool __state)
    {
        __state = __instance != null && __instance.enraged == Scp096PlayerScript.RageState.Enraged;
    }

    public static void Postfix(Scp096PlayerScript __instance, bool __state)
    {
        if (__state && __instance.enraged != Scp096PlayerScript.RageState.Enraged)
            Scp096RageEvents.RaiseRageEnded(PlayerWrapper.Get(__instance.gameObject));
    }
}
#elif SERVER_LE_11
// v10-v11: PlayableScps.Scp096.Windup starts the wind-up (from the pre-wind-up timer, damage or the RA command).
[HarmonyPatch(typeof(global::PlayableScps.Scp096), nameof(global::PlayableScps.Scp096.Windup))]
public static class Scp096EnragingPatch
{
    public static bool Prefix(global::PlayableScps.Scp096 __instance, bool force)
    {
        if (__instance == null || (!force && (__instance.IsPreWindup || !__instance.CanEnrage)))
            return true;

        if (Scp096RageEvents.RaiseEnraging(PlayerWrapper.Get(__instance.Hub)))
            return true;

        __instance._targets.Clear();
        return false;
    }
}

[HarmonyPatch(typeof(global::PlayableScps.Scp096), nameof(global::PlayableScps.Scp096.EndEnrage))]
public static class Scp096RageEndedPatch
{
    public static void Postfix(global::PlayableScps.Scp096 __instance)
    {
        if (__instance != null)
            Scp096RageEvents.RaiseRageEnded(PlayerWrapper.Get(__instance.Hub));
    }
}
#else
// v12+: Scp096RageManager.ServerEnrage starts the rage (state Distressed, then Enraged).
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp096.Scp096RageManager), nameof(global::PlayerRoles.PlayableScps.Scp096.Scp096RageManager.ServerEnrage))]
public static class Scp096EnragingPatch
{
    public static bool Prefix(global::PlayerRoles.PlayableScps.Scp096.Scp096RageManager __instance)
    {
        if (__instance == null || !Mirror.NetworkServer.active || !__instance.Role.TryGetOwner(out ReferenceHub owner))
            return true;

        return Scp096RageEvents.RaiseEnraging(PlayerWrapper.Get(owner));
    }
}

// Every rage state change goes through Scp096StateController.SetRageState (which can be denied by NW plugins).
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp096.Scp096StateController), nameof(global::PlayerRoles.PlayableScps.Scp096.Scp096StateController.SetRageState))]
public static class Scp096RageEndedPatch
{
    public static void Prefix(global::PlayerRoles.PlayableScps.Scp096.Scp096StateController __instance, out global::PlayerRoles.PlayableScps.Scp096.Scp096RageState __state)
    {
        __state = __instance != null ? __instance.RageState : global::PlayerRoles.PlayableScps.Scp096.Scp096RageState.Docile;
    }

    public static void Postfix(global::PlayerRoles.PlayableScps.Scp096.Scp096StateController __instance, global::PlayerRoles.PlayableScps.Scp096.Scp096RageState __state)
    {
        if (__instance == null
            || __instance.RageState != global::PlayerRoles.PlayableScps.Scp096.Scp096RageState.Calming
            || (__state != global::PlayerRoles.PlayableScps.Scp096.Scp096RageState.Enraged && __state != global::PlayerRoles.PlayableScps.Scp096.Scp096RageState.Distressed))
        {
            return;
        }

        if (__instance.Role.TryGetOwner(out ReferenceHub owner))
            Scp096RageEvents.RaiseRageEnded(PlayerWrapper.Get(owner));
    }
}
#endif
