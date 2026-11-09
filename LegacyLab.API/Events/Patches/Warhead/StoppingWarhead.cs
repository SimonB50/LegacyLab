using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Warhead;

using UnityEngine;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Warhead;

#if SERVER_LE_6
[HarmonyPatch(typeof(AlphaWarheadController), nameof(AlphaWarheadController.CancelDetonation), new System.Type[0])]
#elif SERVER_GE_7 && SERVER_LE_11
[HarmonyPatch(typeof(AlphaWarheadController), nameof(AlphaWarheadController.CancelDetonation), new System.Type[] { typeof(GameObject) })]
#elif SERVER_GE_12
[HarmonyPatch(typeof(AlphaWarheadController), nameof(AlphaWarheadController.CancelDetonation), new System.Type[] { typeof(ReferenceHub) })]
#endif
public static class StoppingWarheadPatch
{
    internal static PlayerWrapper CurrentDisablerPlayer { get; set; }

#if SERVER_LE_6
    public static bool Prefix(AlphaWarheadController __instance)
    {
        if (__instance == null || !__instance.inProgress)
        {
            return true;
        }

        if (Features.Wrappers.Warhead.IsLocked)
        {
            return false;
        }

        PlayerWrapper player = CurrentDisablerPlayer;
        var ev = new StoppingWarheadEventArgs(player);
        WarheadEvents.OnStopping(ev);
        return ev.IsAllowed;
    }

    public static void Postfix(AlphaWarheadController __instance)
    {
        if (__instance != null && !__instance.inProgress)
        {
            PlayerWrapper player = CurrentDisablerPlayer;
            WarheadEvents.OnStopped(new StoppedWarheadEventArgs(player));
        }
    }
#elif SERVER_GE_7 && SERVER_LE_11
    public static bool Prefix(AlphaWarheadController __instance, GameObject disabler)
    {
        if (__instance == null || !__instance.inProgress)
        {
            return true;
        }

#if SERVER_GE_7 && SERVER_LE_9
        if (Features.Wrappers.Warhead.IsLocked)
        {
            return false;
        }
#endif

        PlayerWrapper player = disabler != null ? PlayerWrapper.Get(disabler) : CurrentDisablerPlayer;
        var ev = new StoppingWarheadEventArgs(player);
        WarheadEvents.OnStopping(ev);
        return ev.IsAllowed;
    }

    public static void Postfix(AlphaWarheadController __instance, GameObject disabler)
    {
        if (__instance != null && !__instance.inProgress)
        {
            PlayerWrapper player = disabler != null ? PlayerWrapper.Get(disabler) : CurrentDisablerPlayer;
            WarheadEvents.OnStopped(new StoppedWarheadEventArgs(player));
        }
    }
#elif SERVER_GE_12
    public static bool Prefix(AlphaWarheadController __instance, ReferenceHub disabler)
    {
        if (__instance == null || !AlphaWarheadController.InProgress)
        {
            return true;
        }

        PlayerWrapper player = disabler != null ? PlayerWrapper.Get(disabler) : CurrentDisablerPlayer;
        var ev = new StoppingWarheadEventArgs(player);
        WarheadEvents.OnStopping(ev);
        return ev.IsAllowed;
    }

    public static void Postfix(AlphaWarheadController __instance, ReferenceHub disabler)
    {
        if (__instance != null && !AlphaWarheadController.InProgress)
        {
            PlayerWrapper player = disabler != null ? PlayerWrapper.Get(disabler) : CurrentDisablerPlayer;
            WarheadEvents.OnStopped(new StoppedWarheadEventArgs(player));
        }
    }
#endif
}
