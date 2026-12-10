using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Warhead;

using UnityEngine;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Warhead;

#if SERVER_LE_8
[HarmonyPatch(typeof(global::PlayerInteract), "CmdSwitchAWButton")]
#elif SERVER_GE_9 && SERVER_LE_10
[HarmonyPatch(typeof(global::PlayerInteract), nameof(global::PlayerInteract.CallCmdSwitchAWButton))]
#elif SERVER_GE_11 && SERVER_LE_13
[HarmonyPatch(typeof(global::PlayerInteract), "UserCode_CmdSwitchAWButton")]
#elif SERVER_GE_14
[HarmonyPatch(typeof(AlphaWarheadActivationPanel), nameof(AlphaWarheadActivationPanel.ServerInteractKeycard))]
#endif
public static class ChangingButtonPatch
{
#if SERVER_GE_14
    public static bool Prefix(AlphaWarheadActivationPanel __instance, ReferenceHub ply)
    {
        if (__instance == null || ply == null || __instance._unlocked)
        {
            return true;
        }

        PlayerWrapper player = PlayerWrapper.Get(ply);
        if (player == null)
        {
            return true;
        }

        var ev = new ChangingWarheadButtonEventArgs(player, false, true);
        WarheadEvents.OnChangingButton(ev);
        return ev.IsAllowed;
    }
#else
    public static bool Prefix(global::PlayerInteract __instance)
    {
        if (__instance == null)
        {
            return true;
        }

        AlphaWarheadOutsitePanel panel = Features.Wrappers.Warhead.OutsitePanel;
        if (panel == null || panel.keycardEntered)
        {
            return true;
        }

        PlayerWrapper player = PlayerWrapper.Get(__instance.gameObject);
        if (player == null)
        {
            return true;
        }

        var ev = new ChangingWarheadButtonEventArgs(player, panel.keycardEntered, !panel.keycardEntered);
        WarheadEvents.OnChangingButton(ev);
        return ev.IsAllowed;
    }
#endif
}
