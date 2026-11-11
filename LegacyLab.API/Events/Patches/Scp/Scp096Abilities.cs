#if SERVER_GE_10
using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Scp;

#if SERVER_GE_12
using System.Collections.Generic;
using System.Reflection.Emit;
#else
using Interactables.Interobjects.DoorUtils;

using UnityEngine;
#endif

using DoorWrapper = LegacyLab.API.Features.Wrappers.Door;
using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Scp;

internal static class Scp096AbilityEvents
{
    internal static bool RaiseAddingTarget(ReferenceHub scp096, ReferenceHub target)
    {
        PlayerWrapper scp = PlayerWrapper.Get(scp096);
        PlayerWrapper player = PlayerWrapper.Get(target);
        if (scp == null || player == null)
            return true;

        var ev = new Scp096AddingTargetEventArgs(scp, player);
        ScpEvents.OnScp096AddingTarget(ev);
        return ev.IsAllowed;
    }

    internal static bool RaiseCharging(ReferenceHub scp096)
    {
        PlayerWrapper scp = PlayerWrapper.Get(scp096);
        if (scp == null)
            return true;

        var ev = new Scp096ChargingEventArgs(scp);
        ScpEvents.OnScp096Charging(ev);
        return ev.IsAllowed;
    }

    internal static bool RaisePryingGate(ReferenceHub scp096, global::Interactables.Interobjects.PryableDoor gate)
    {
        PlayerWrapper scp = PlayerWrapper.Get(scp096);
        DoorWrapper door = DoorWrapper.Get(gate);
        if (scp == null || door == null)
            return true;

        var ev = new Scp096PryingGateEventArgs(scp, door);
        ScpEvents.OnScp096PryingGate(ev);
        return ev.IsAllowed;
    }
}

#if SERVER_LE_11
// v10-v11: PlayableScps.Scp096 keeps the targets itself; the checks of AddTarget / Charge / PryGate are replayed.
[HarmonyPatch(typeof(global::PlayableScps.Scp096), nameof(global::PlayableScps.Scp096.AddTarget))]
public static class Scp096AddingTargetPatch
{
    public static bool Prefix(global::PlayableScps.Scp096 __instance, GameObject target)
    {
        ReferenceHub hub = target != null ? ReferenceHub.GetHub(target) : null;
        if (__instance == null || hub == null || !__instance.CanReceiveTargets || __instance._targets.Contains(hub))
            return true;

        return Scp096AbilityEvents.RaiseAddingTarget(__instance.Hub, hub);
    }
}

[HarmonyPatch(typeof(global::PlayableScps.Scp096), nameof(global::PlayableScps.Scp096.Charge))]
public static class Scp096ChargingPatch
{
    public static bool Prefix(global::PlayableScps.Scp096 __instance)
    {
        if (__instance == null || !__instance.CanCharge)
            return true;

        return Scp096AbilityEvents.RaiseCharging(__instance.Hub);
    }
}

[HarmonyPatch(typeof(global::PlayableScps.Scp096), nameof(global::PlayableScps.Scp096.PryGate))]
public static class Scp096PryingGatePatch
{
    public static bool Prefix(global::PlayableScps.Scp096 __instance, global::Interactables.Interobjects.PryableDoor gate)
    {
        if (__instance == null || gate == null || !__instance.Charging || !__instance.Enraged)
            return true;

#if SERVER_IS_11
        if (__instance.PryingGate)
            return true;

        if (gate._blockPryingMask != DoorLockReason.None && (((DoorLockReason)gate.ActiveLocks) & gate._blockPryingMask) != 0)
            return true;
#endif

        if (gate.TargetState || gate.GetExactState() > 0f || !gate.AllowInteracting(null, 0))
            return true;

        return Scp096AbilityEvents.RaisePryingGate(__instance.Hub, gate);
    }
}
#else
// v12+: AddTarget, the charge and PryableDoor.TryPryGate raise NW events right before acting; the LegacyLab events are
// chained after them.
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp096.Scp096TargetsTracker), nameof(global::PlayerRoles.PlayableScps.Scp096.Scp096TargetsTracker.AddTarget))]
public static class Scp096AddingTargetPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return ScpTranspilers.ChainAfterExecuteEvent(instructions, AccessTools.Method(typeof(Scp096AddingTargetPatch), nameof(OnAdding)), "Scp096AddingTarget", OpCodes.Ldarg_0, OpCodes.Ldarg_1);
    }

    public static bool OnAdding(bool allowed, global::PlayerRoles.PlayableScps.Scp096.Scp096TargetsTracker tracker, ReferenceHub target)
    {
        if (!allowed)
            return false;

        return !tracker.Role.TryGetOwner(out ReferenceHub owner) || Scp096AbilityEvents.RaiseAddingTarget(owner, target);
    }
}

[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp096.Scp096ChargeAbility), nameof(global::PlayerRoles.PlayableScps.Scp096.Scp096ChargeAbility.ServerProcessCmd))]
public static class Scp096ChargingPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return ScpTranspilers.ChainAfterExecuteEvent(instructions, AccessTools.Method(typeof(Scp096ChargingPatch), nameof(OnCharging)), "Scp096Charging", OpCodes.Ldarg_0);
    }

    public static bool OnCharging(bool allowed, global::PlayerRoles.PlayableScps.Scp096.Scp096ChargeAbility ability)
    {
        if (!allowed)
            return false;

        return !ability.Role.TryGetOwner(out ReferenceHub owner) || Scp096AbilityEvents.RaiseCharging(owner);
    }
}

[HarmonyPatch(typeof(global::Interactables.Interobjects.PryableDoor), nameof(global::Interactables.Interobjects.PryableDoor.TryPryGate))]
public static class Scp096PryingGatePatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return ScpTranspilers.ChainAfterExecuteEvent(instructions, AccessTools.Method(typeof(Scp096PryingGatePatch), nameof(OnPrying)), "Scp096PryingGate", OpCodes.Ldarg_0, OpCodes.Ldarg_1);
    }

    public static bool OnPrying(bool allowed, global::Interactables.Interobjects.PryableDoor gate, ReferenceHub player)
    {
        if (!allowed)
            return false;

        return player == null || Scp096AbilityEvents.RaisePryingGate(player, gate);
    }
}
#endif
#endif
