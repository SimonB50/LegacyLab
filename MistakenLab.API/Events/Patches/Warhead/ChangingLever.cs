using HarmonyLib;

using MistakenLab.API.Events.EventArgs.Warhead;

using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.Patches.Warhead;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
[HarmonyPatch(typeof(global::PlayerInteract), "CmdUsePanel")]
#elif SERVER_IS_9
[HarmonyPatch(typeof(global::PlayerInteract), nameof(global::PlayerInteract.CallCmdUsePanel))]
#elif SERVER_IS_10
[HarmonyPatch(typeof(global::PlayerInteract), nameof(global::PlayerInteract.CallCmdUsePanel))]
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch(typeof(global::PlayerInteract), "UserCode_CmdUsePanel")]
#endif
public static class ChangingLeverPatch
{
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
    public static bool Prefix(global::PlayerInteract __instance, string n)
    {
        if (__instance == null || n == null)
        {
            return true;
        }

        if (n.Contains("cancel"))
        {
            StoppingWarheadPatch.CurrentDisablerPlayer = PlayerWrapper.Get(__instance.gameObject);
            return true;
        }

        if (!n.Contains("lever"))
        {
            return true;
        }

        AlphaWarheadNukesitePanel nukeside = AlphaWarheadOutsitePanel.nukeside;
        if (nukeside == null)
        {
            return true;
        }

        PlayerWrapper player = PlayerWrapper.Get(__instance.gameObject);
        if (player == null)
        {
            return true;
        }

        bool cur = nukeside.enabled;
        var ev = new ChangingWarheadLeverEventArgs(player, cur, !cur);
        WarheadEvents.OnChangingLever(ev);
        return ev.IsAllowed;
    }

    public static void Postfix(global::PlayerInteract __instance, string n)
    {
        StoppingWarheadPatch.CurrentDisablerPlayer = null;
    }
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public static bool Prefix(global::PlayerInteract __instance, global::PlayerInteract.AlphaPanelOperations n)
    {
        if (__instance == null)
        {
            return true;
        }

        if (n == global::PlayerInteract.AlphaPanelOperations.Cancel)
        {
            StoppingWarheadPatch.CurrentDisablerPlayer = PlayerWrapper.Get(__instance.gameObject);
            return true;
        }

        if (n != global::PlayerInteract.AlphaPanelOperations.Lever)
        {
            return true;
        }

        AlphaWarheadNukesitePanel nukeside = AlphaWarheadOutsitePanel.nukeside;
        if (nukeside == null)
        {
            return true;
        }

        PlayerWrapper player = PlayerWrapper.Get(__instance.gameObject);
        if (player == null)
        {
            return true;
        }

        bool cur = nukeside.enabled;
        var ev = new ChangingWarheadLeverEventArgs(player, cur, !cur);
        WarheadEvents.OnChangingLever(ev);
        return ev.IsAllowed;
    }

    public static void Postfix(global::PlayerInteract __instance, global::PlayerInteract.AlphaPanelOperations n)
    {
        StoppingWarheadPatch.CurrentDisablerPlayer = null;
    }
#endif
}
