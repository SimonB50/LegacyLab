using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Warhead;

#if SERVER_GE_12
using PlayerRoles;
#endif

using UnityEngine;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Warhead;

#if SERVER_LE_13
#if SERVER_LE_8
[HarmonyPatch(typeof(global::PlayerInteract), "CmdDetonateWarhead")]
#elif SERVER_GE_9 && SERVER_LE_10
[HarmonyPatch(typeof(global::PlayerInteract), nameof(global::PlayerInteract.CallCmdDetonateWarhead))]
#elif SERVER_GE_11
[HarmonyPatch(typeof(global::PlayerInteract), "UserCode_CmdDetonateWarhead")]
#endif
public static class PlayerInteractCmdDetonateWarheadPatch
{
    public static void Prefix(global::PlayerInteract __instance)
    {
        if (__instance != null)
        {
            StartingWarheadPatch.CurrentTriggerPlayer = PlayerWrapper.Get(__instance.gameObject);
        }
    }

    public static void Postfix()
    {
        StartingWarheadPatch.CurrentTriggerPlayer = null;
    }
}
#endif

[HarmonyPatch(typeof(AlphaWarheadController), nameof(AlphaWarheadController.StartDetonation))]
public static class StartingWarheadPatch
{
    internal static PlayerWrapper CurrentTriggerPlayer { get; set; }

#if SERVER_LE_10
    public static bool Prefix(AlphaWarheadController __instance)
    {
        if (__instance == null || __instance.inProgress)
        {
            return true;
        }

#if SERVER_LE_9
        if (Features.Wrappers.Warhead.IsLocked)
        {
            return false;
        }
#endif

        PlayerWrapper player = CurrentTriggerPlayer;
        var ev = new StartingWarheadEventArgs(player, false);
        WarheadEvents.OnStarting(ev);
        return ev.IsAllowed;
    }

    public static void Postfix(AlphaWarheadController __instance)
    {
        if (__instance != null && __instance.inProgress)
        {
            PlayerWrapper player = CurrentTriggerPlayer;
            WarheadEvents.OnStarted(new StartedWarheadEventArgs(player, false));
        }
    }
#elif SERVER_IS_11
    public static bool Prefix(AlphaWarheadController __instance, bool automatic, bool instant)
    {
        if (__instance == null || __instance.inProgress)
        {
            return true;
        }

        PlayerWrapper player = CurrentTriggerPlayer;
        var ev = new StartingWarheadEventArgs(player, automatic);
        WarheadEvents.OnStarting(ev);
        return ev.IsAllowed;
    }

    public static void Postfix(AlphaWarheadController __instance, bool automatic, bool instant)
    {
        if (__instance != null && __instance.inProgress)
        {
            PlayerWrapper player = CurrentTriggerPlayer;
            WarheadEvents.OnStarted(new StartedWarheadEventArgs(player, automatic));
        }
    }
#elif SERVER_GE_12
    public static bool Prefix(AlphaWarheadController __instance, bool isAutomatic, bool suppressSubtitles, ReferenceHub trigger)
    {
        if (__instance == null || AlphaWarheadController.InProgress)
        {
            return true;
        }

        PlayerWrapper player = trigger != null ? PlayerWrapper.Get(trigger) : CurrentTriggerPlayer;
        var ev = new StartingWarheadEventArgs(player, isAutomatic);
        WarheadEvents.OnStarting(ev);
        return ev.IsAllowed;
    }

    public static void Postfix(AlphaWarheadController __instance, bool isAutomatic, bool suppressSubtitles, ReferenceHub trigger)
    {
        if (__instance != null && AlphaWarheadController.InProgress)
        {
            PlayerWrapper player = trigger != null ? PlayerWrapper.Get(trigger) : CurrentTriggerPlayer;
            WarheadEvents.OnStarted(new StartedWarheadEventArgs(player, isAutomatic));
        }
    }
#endif
}
