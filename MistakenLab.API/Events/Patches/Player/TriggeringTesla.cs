#if !SERVER_IS_6
using System.Collections.Generic;

using HarmonyLib;

using MistakenLab.API.Events.EventArgs.Player;

using UnityEngine;

using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;
using TeslaGateWrapper = MistakenLab.API.Features.Wrappers.TeslaGate;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_5
[HarmonyPatch(typeof(global::TeslaGate), nameof(global::TeslaGate.Trigger))]
public static class TriggeringTeslaPatch
{
    [HarmonyPrefix]
    public static bool Prefix(global::TeslaGate __instance, bool isKiller, GameObject other)
    {
        if (isKiller || __instance == null || __instance.animInProgress || other == null)
            return true;

        PlayerWrapper player = PlayerWrapper.Get(other);
        TeslaGateWrapper teslaGate = TeslaGateWrapper.Get(__instance);
        if (player == null || teslaGate == null)
            return true;

        var ev = new TriggeringTeslaEventArgs(player, teslaGate, true);
        PlayerEvents.OnTriggeringTesla(ev);
        return ev.IsAllowed;
    }
}
#elif SERVER_IS_7 || SERVER_IS_8
[HarmonyPatch(typeof(global::TeslaGate), "PlayersInRange")]
public static class TriggeringTeslaPatch
{
    [HarmonyPostfix]
    public static void Postfix(global::TeslaGate __instance, bool hurtRange, ref PlayerStats[] __result)
    {
        if (hurtRange || __instance == null || __instance.inProgress || __result == null || __result.Length == 0)
            return;

        TeslaGateWrapper teslaGate = TeslaGateWrapper.Get(__instance);
        if (teslaGate == null)
            return;

        List<PlayerStats> allowed = new(__result.Length);
        for (int i = 0; i < __result.Length; i++)
        {
            PlayerStats stats = __result[i];
            if (stats == null)
                continue;

            PlayerWrapper player = PlayerWrapper.Get(stats.gameObject);
            if (player == null)
            {
                allowed.Add(stats);
                continue;
            }

            var ev = new TriggeringTeslaEventArgs(player, teslaGate, true);
            PlayerEvents.OnTriggeringTesla(ev);
            if (ev.IsAllowed)
                allowed.Add(stats);
        }

        if (allowed.Count != __result.Length)
            __result = allowed.ToArray();
    }
}
#elif SERVER_IS_9
[HarmonyPatch(typeof(global::TeslaGate), "PlayersInRange")]
public static class TriggeringTeslaPatch
{
    [HarmonyPostfix]
    public static void Postfix(global::TeslaGate __instance, bool hurtRange, List<PlayerStats> __result)
    {
        if (hurtRange || __instance == null || __instance.inProgress || __result == null || __result.Count == 0)
            return;

        TeslaGateWrapper teslaGate = TeslaGateWrapper.Get(__instance);
        if (teslaGate == null)
            return;

        for (int i = __result.Count - 1; i >= 0; i--)
        {
            PlayerStats stats = __result[i];
            if (stats == null)
                continue;

            PlayerWrapper player = PlayerWrapper.Get(stats.gameObject);
            if (player == null)
                continue;

            var ev = new TriggeringTeslaEventArgs(player, teslaGate, true);
            PlayerEvents.OnTriggeringTesla(ev);
            if (!ev.IsAllowed)
                __result.RemoveAt(i);
        }
    }
}
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch(typeof(global::TeslaGate), nameof(global::TeslaGate.PlayerInRange))]
public static class TriggeringTeslaPatch
{
    [HarmonyPostfix]
    public static void Postfix(global::TeslaGate __instance, ReferenceHub player, ref bool __result)
    {
        if (!__result || __instance == null || __instance.InProgress || player == null)
            return;

        PlayerWrapper ply = PlayerWrapper.Get(player.gameObject);
        TeslaGateWrapper teslaGate = TeslaGateWrapper.Get(__instance);
        if (ply == null || teslaGate == null)
            return;

        var ev = new TriggeringTeslaEventArgs(ply, teslaGate, true);
        PlayerEvents.OnTriggeringTesla(ev);
        if (!ev.IsAllowed)
            __result = false;
    }
}
#endif
#endif
