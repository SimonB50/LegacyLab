using System;

using HarmonyLib;

using MistakenLab.API.Enums;
using MistakenLab.API.Events.EventArgs.Scp914;
using UnityEngine;

using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;
using Scp914Wrapper = MistakenLab.API.Features.Wrappers.Scp914;

namespace MistakenLab.API.Events.Patches.Scp914;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
[HarmonyPatch(typeof(global::PlayerInteract), nameof(global::PlayerInteract.CallRpcUse914))]
public static class ActivatingScp914Patch
{
    public static bool Prefix(global::PlayerInteract __instance)
    {
        if (__instance == null || global::Scp914.singleton == null || global::Scp914.singleton.working)
        {
            return false;
        }

        PlayerWrapper player = PlayerWrapper.Get(__instance.gameObject);
        var ev = new ActivatingScp914EventArgs(player, Scp914Wrapper.KnobStatus, !Scp914Wrapper.IsLocked);
        Scp914Events.OnActivating(ev);
        if (!ev.IsAllowed)
        {
            return false;
        }

        if (ev.KnobSetting != Scp914Wrapper.KnobStatus)
        {
            Scp914Wrapper.KnobStatus = ev.KnobSetting;
        }

        return true;
    }

    public static void Postfix(global::PlayerInteract __instance)
    {
        if (global::Scp914.singleton != null && global::Scp914.singleton.working)
        {
            PlayerWrapper player = __instance != null ? PlayerWrapper.Get(__instance.gameObject) : null;
            Scp914Events.OnActivated(new ActivatedScp914EventArgs(player, Scp914Wrapper.KnobStatus));
        }
    }
}

[HarmonyPatch(typeof(global::PlayerInteract), "CmdChange914knob")]
public static class PlayerInteractCmdChange914KnobPatch
{
    public static void Prefix(global::PlayerInteract __instance)
    {
        if (__instance != null)
        {
            ChangingKnobSettingPatch.CurrentTriggerPlayer = PlayerWrapper.Get(__instance.gameObject);
        }
    }

    public static void Postfix()
    {
        ChangingKnobSettingPatch.CurrentTriggerPlayer = null;
    }
}

[HarmonyPatch(typeof(global::Scp914), nameof(global::Scp914.ChangeKnobStatus))]
public static class ChangingKnobSettingPatch
{
    internal static PlayerWrapper CurrentTriggerPlayer { get; set; }

    public static bool Prefix(global::Scp914 __instance)
    {
        if (__instance == null || __instance.working || __instance.cooldown >= 0f)
        {
            return false;
        }

        Scp914KnobSetting oldSetting = (Scp914KnobSetting)Mathf.Clamp(__instance.knobStatus, 0, 4);
        Scp914KnobSetting nextSetting = (int)oldSetting + 1 > (int)Scp914KnobSetting.VeryFine
            ? Scp914KnobSetting.Rough
            : oldSetting + 1;

        var ev = new ChangingKnobSettingEventArgs(CurrentTriggerPlayer, oldSetting, nextSetting, !Scp914Wrapper.IsLocked);
        Scp914Events.OnChangingKnobSetting(ev);
        if (!ev.IsAllowed)
        {
            return false;
        }

        __instance.cooldown = 0.2f;
        __instance.NetworkknobStatus = (int)ev.KnobSetting;
        Scp914Events.OnChangedKnobSetting(new ChangedKnobSettingEventArgs(CurrentTriggerPlayer, oldSetting, ev.KnobSetting));
        return false;
    }
}
#elif SERVER_IS_9 || SERVER_IS_10
[HarmonyPatch(typeof(global::PlayerInteract), nameof(global::PlayerInteract.CallCmdUse914))]
public static class PlayerInteractCallCmdUse914Patch
{
    public static void Prefix(global::PlayerInteract __instance)
    {
        if (__instance != null)
        {
            ActivatingScp914Patch.CurrentTriggerPlayer = PlayerWrapper.Get(__instance.gameObject);
        }
    }

    public static void Postfix()
    {
        ActivatingScp914Patch.CurrentTriggerPlayer = null;
    }
}

[HarmonyPatch(typeof(global::Scp914.Scp914Machine), nameof(global::Scp914.Scp914Machine.RpcActivate))]
public static class ActivatingScp914Patch
{
    internal static PlayerWrapper CurrentTriggerPlayer { get; set; }

    public static bool Prefix(global::Scp914.Scp914Machine __instance)
    {
        if (__instance == null || __instance.working)
        {
            return false;
        }

        var ev = new ActivatingScp914EventArgs(CurrentTriggerPlayer, Scp914Wrapper.KnobStatus, !Scp914Wrapper.IsLocked);
        Scp914Events.OnActivating(ev);
        if (!ev.IsAllowed)
        {
            return false;
        }

        if (ev.KnobSetting != Scp914Wrapper.KnobStatus)
        {
            Scp914Wrapper.KnobStatus = ev.KnobSetting;
        }

        return true;
    }

    public static void Postfix(global::Scp914.Scp914Machine __instance, double time)
    {
        if (__instance == null)
        {
            return;
        }

        if (!__instance.working)
        {
            __instance.CallRpcActivate(time);
        }

        if (__instance.working)
        {
            Scp914Events.OnActivated(new ActivatedScp914EventArgs(CurrentTriggerPlayer, Scp914Wrapper.KnobStatus));
        }
    }
}

[HarmonyPatch(typeof(global::PlayerInteract), nameof(global::PlayerInteract.CallCmdChange914Knob))]
public static class PlayerInteractCallCmdChange914KnobPatch
{
    public static void Prefix(global::PlayerInteract __instance)
    {
        if (__instance != null)
        {
            ChangingKnobSettingPatch.CurrentTriggerPlayer = PlayerWrapper.Get(__instance.gameObject);
        }
    }

    public static void Postfix()
    {
        ChangingKnobSettingPatch.CurrentTriggerPlayer = null;
    }
}

[HarmonyPatch(typeof(global::Scp914.Scp914Machine), nameof(global::Scp914.Scp914Machine.ChangeKnobStatus))]
public static class ChangingKnobSettingPatch
{
    internal static PlayerWrapper CurrentTriggerPlayer { get; set; }

    public static bool Prefix(global::Scp914.Scp914Machine __instance)
    {
        if (__instance == null || __instance.working || Math.Abs(__instance.curKnobCooldown) > 0.001f)
        {
            return false;
        }

        Scp914KnobSetting oldSetting = (Scp914KnobSetting)__instance.knobState;
        Scp914KnobSetting nextSetting = (int)oldSetting + 1 > (int)Scp914KnobSetting.VeryFine
            ? Scp914KnobSetting.Rough
            : oldSetting + 1;

        var ev = new ChangingKnobSettingEventArgs(CurrentTriggerPlayer, oldSetting, nextSetting, !Scp914Wrapper.IsLocked);
        Scp914Events.OnChangingKnobSetting(ev);
        if (!ev.IsAllowed)
        {
            return false;
        }

        __instance.curKnobCooldown = __instance.knobCooldown;
        __instance.NetworkknobState = (global::Scp914.Scp914Knob)ev.KnobSetting;
        Scp914Events.OnChangedKnobSetting(new ChangedKnobSettingEventArgs(CurrentTriggerPlayer, oldSetting, ev.KnobSetting));
        return false;
    }
}
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch(typeof(global::Scp914.Scp914Controller), nameof(global::Scp914.Scp914Controller.ServerInteract))]
public static class InteractingScp914Patch
{
    public static bool Prefix(global::Scp914.Scp914Controller __instance, ReferenceHub ply, byte colliderId)
    {
        if (__instance == null || __instance._remainingCooldown > 0f)
        {
            return false;
        }

        PlayerWrapper player = PlayerWrapper.Get(ply);
        if (colliderId == 0)
        {
            Scp914KnobSetting oldSetting = (Scp914KnobSetting)__instance._knobSetting;
            Scp914KnobSetting nextSetting = (int)oldSetting + 1 > (int)Scp914KnobSetting.VeryFine
                ? Scp914KnobSetting.Rough
                : oldSetting + 1;

            var knobEv = new ChangingKnobSettingEventArgs(player, oldSetting, nextSetting, !Scp914Wrapper.IsLocked);
            Scp914Events.OnChangingKnobSetting(knobEv);
            if (!knobEv.IsAllowed)
            {
                return false;
            }

            __instance._remainingCooldown = __instance._knobChangeCooldown;
            __instance.Network_knobSetting = (global::Scp914.Scp914KnobSetting)knobEv.KnobSetting;
            __instance.RpcPlaySound(0);
            Scp914Events.OnChangedKnobSetting(new ChangedKnobSettingEventArgs(player, oldSetting, knobEv.KnobSetting));
            return false;
        }

        if (colliderId == 1)
        {
            Scp914KnobSetting currentSetting = (Scp914KnobSetting)__instance._knobSetting;
            var activateEv = new ActivatingScp914EventArgs(player, currentSetting, !Scp914Wrapper.IsLocked);
            Scp914Events.OnActivating(activateEv);
            if (!activateEv.IsAllowed)
            {
                return false;
            }

            if (activateEv.KnobSetting != currentSetting)
            {
                __instance.Network_knobSetting = (global::Scp914.Scp914KnobSetting)activateEv.KnobSetting;
            }

            __instance._remainingCooldown = __instance._totalSequenceTime;
            __instance._isUpgrading = true;
            __instance._itemsAlreadyUpgraded = false;
            __instance.RpcPlaySound(1);
            Scp914Events.OnActivated(new ActivatedScp914EventArgs(player, activateEv.KnobSetting));
            return false;
        }

        return false;
    }
}
#endif
