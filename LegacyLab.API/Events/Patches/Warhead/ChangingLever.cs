using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Warhead;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Warhead;

#if SERVER_LE_8
[HarmonyPatch(typeof(global::PlayerInteract), "CmdUsePanel")]
#elif SERVER_GE_9 && SERVER_LE_10
[HarmonyPatch(typeof(global::PlayerInteract), nameof(global::PlayerInteract.CallCmdUsePanel))]
#elif SERVER_GE_11 && SERVER_LE_12
[HarmonyPatch(typeof(global::PlayerInteract), "UserCode_CmdUsePanel")]
#elif SERVER_IS_13
[HarmonyPatch(typeof(global::PlayerInteract), "UserCode_CmdUsePanel__AlphaPanelOperations")]
#elif SERVER_GE_14
[HarmonyPatch(typeof(AlphaWarheadNukesitePanel), nameof(AlphaWarheadNukesitePanel.ServerInteract))]
#endif
public static class ChangingLeverPatch
{
#if SERVER_LE_9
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
#elif SERVER_GE_14
    public static bool Prefix(AlphaWarheadNukesitePanel __instance, ReferenceHub ply, byte colliderId)
    {
        if (__instance == null || ply == null)
        {
            return true;
        }

        if (colliderId == (byte)AlphaWarheadNukesitePanel.PanelColliderId.Cancel)
        {
            StoppingWarheadPatch.CurrentDisablerPlayer = PlayerWrapper.Get(ply);
            return true;
        }

        // The game ignores the lever while it is still moving.
        if (colliderId != (byte)AlphaWarheadNukesitePanel.PanelColliderId.Lever || (__instance._leverStatus > 0f && __instance._leverStatus < 1f))
        {
            return true;
        }

        PlayerWrapper player = PlayerWrapper.Get(ply);
        if (player == null)
        {
            return true;
        }

        bool cur = __instance.enabled;
        var ev = new ChangingWarheadLeverEventArgs(player, cur, !cur);
        WarheadEvents.OnChangingLever(ev);
        return ev.IsAllowed;
    }

    public static void Postfix()
    {
        StoppingWarheadPatch.CurrentDisablerPlayer = null;
    }
#elif SERVER_GE_10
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
