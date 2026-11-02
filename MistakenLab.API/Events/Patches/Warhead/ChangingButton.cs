using HarmonyLib;

using MistakenLab.API.Events.EventArgs.Warhead;

using UnityEngine;

using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.Patches.Warhead;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
[HarmonyPatch(typeof(global::PlayerInteract), "CmdSwitchAWButton")]
#elif SERVER_IS_9 || SERVER_IS_10
[HarmonyPatch(typeof(global::PlayerInteract), nameof(global::PlayerInteract.CallCmdSwitchAWButton))]
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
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

        GameObject panelObj = GameObject.Find("OutsitePanelScript");
        if (panelObj == null)
        {
            return true;
        }

        AlphaWarheadOutsitePanel panel = panelObj.GetComponentInParent<AlphaWarheadOutsitePanel>();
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
