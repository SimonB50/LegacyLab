using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Warhead;

using UnityEngine;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Warhead;

#if SERVER_LE_8
[HarmonyPatch(typeof(global::PlayerInteract), "CmdSwitchAWButton")]
#elif SERVER_GE_9 && SERVER_LE_10
[HarmonyPatch(typeof(global::PlayerInteract), nameof(global::PlayerInteract.CallCmdSwitchAWButton))]
#elif SERVER_GE_11
[HarmonyPatch(typeof(global::PlayerInteract), "UserCode_CmdSwitchAWButton")]
#endif
public static class ChangingButtonPatch
{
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
}
