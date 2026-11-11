#if SERVER_GE_11
using System.Collections.Generic;
using System.Reflection.Emit;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Scp;

using UnityEngine;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Scp;

internal static class Scp173AbilityEvents
{
    internal static bool RaisePlacingTantrum(ReferenceHub scp173)
    {
        PlayerWrapper scp = PlayerWrapper.Get(scp173);
        if (scp == null)
            return true;

        var ev = new Scp173PlacingTantrumEventArgs(scp);
        ScpEvents.OnScp173PlacingTantrum(ev);
        return ev.IsAllowed;
    }

    internal static bool RaiseUsingBreakneck(ReferenceHub scp173)
    {
        PlayerWrapper scp = PlayerWrapper.Get(scp173);
        if (scp == null)
            return true;

        var ev = new Scp173UsingBreakneckEventArgs(scp);
        ScpEvents.OnScp173UsingBreakneck(ev);
        return ev.IsAllowed;
    }

    internal static bool RaiseBlinking(ReferenceHub scp173, Vector3 destination)
    {
        PlayerWrapper scp = PlayerWrapper.Get(scp173);
        if (scp == null)
            return true;

        var ev = new Scp173BlinkingEventArgs(scp, destination.x, destination.y, destination.z);
        ScpEvents.OnScp173Blinking(ev);
        return ev.IsAllowed;
    }
}

#if SERVER_IS_11
// v11: PlayableScps.Scp173 handles the abilities server-side (v5-v10 blink on the client and have no other abilities).
[HarmonyPatch(typeof(global::PlayableScps.Scp173), nameof(global::PlayableScps.Scp173.ServerDoTantrum))]
public static class Scp173PlacingTantrumPatch
{
    public static bool Prefix(global::PlayableScps.Scp173 __instance)
    {
        if (__instance == null || __instance._tantrumCooldownRemaining > 0f || __instance._isObserved)
            return true;

        return Scp173AbilityEvents.RaisePlacingTantrum(__instance.Hub);
    }
}

[HarmonyPatch(typeof(global::PlayableScps.Scp173), nameof(global::PlayableScps.Scp173.ServerDoBreakneckSpeeds))]
public static class Scp173UsingBreakneckPatch
{
    public static bool Prefix(global::PlayableScps.Scp173 __instance)
    {
        // Only activation is reported (the same command turns it off).
        if (__instance == null || __instance._breakneckSpeedsCooldownRemaining > 0f || __instance.BreakneckSpeedsActive)
            return true;

        return Scp173AbilityEvents.RaiseUsingBreakneck(__instance.Hub);
    }
}

// The blink validation uses physics overlap checks (UnityEngine.PhysicsModule, not referenced); the event is inserted
// right after the last early return, before the player is moved.
[HarmonyPatch(typeof(global::PlayableScps.Scp173), nameof(global::PlayableScps.Scp173.ServerHandleBlinkMessage))]
public static class Scp173BlinkingPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        return ScpTranspilers.GuardAfterLastCheck(
            instructions,
            generator,
            method => method.Name == "ForcePosition",
            AccessTools.Method(typeof(Scp173BlinkingPatch), nameof(OnBlinking)),
            "Scp173Blinking",
            OpCodes.Ldarg_0,
            OpCodes.Ldarg_1);
    }

    public static bool OnBlinking(global::PlayableScps.Scp173 scp173, Vector3 blinkPos)
    {
        return Scp173AbilityEvents.RaiseBlinking(scp173.Hub, blinkPos);
    }
}
#else
// v12+: tantrum raises an NW event (chained); breakneck toggles IsActive (wrapped); the blink destination comes from
// Scp173MovementModule.TryGetTeleportPos inside TryBlink (wrapped: a cancelled blink makes TryBlink fail).
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp173.Scp173TantrumAbility), nameof(global::PlayerRoles.PlayableScps.Scp173.Scp173TantrumAbility.ServerProcessCmd))]
public static class Scp173PlacingTantrumPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return ScpTranspilers.ChainAfterExecuteEvent(instructions, AccessTools.Method(typeof(Scp173PlacingTantrumPatch), nameof(OnPlacing)), "Scp173PlacingTantrum", OpCodes.Ldarg_0);
    }

    public static bool OnPlacing(bool allowed, global::PlayerRoles.PlayableScps.Scp173.Scp173TantrumAbility ability)
    {
        return allowed && Scp173AbilityEvents.RaisePlacingTantrum(ability.Owner);
    }
}

[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp173.Scp173BreakneckSpeedsAbility), nameof(global::PlayerRoles.PlayableScps.Scp173.Scp173BreakneckSpeedsAbility.ServerProcessCmd))]
public static class Scp173UsingBreakneckPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return ScpTranspilers.ReplaceCalls(
            instructions,
            method => method.Name == "set_IsActive",
            AccessTools.Method(typeof(Scp173UsingBreakneckPatch), nameof(SetActive)),
            "Scp173UsingBreakneck");
    }

    public static void SetActive(global::PlayerRoles.PlayableScps.Scp173.Scp173BreakneckSpeedsAbility ability, bool value)
    {
        if (value && !Scp173AbilityEvents.RaiseUsingBreakneck(ability.Owner))
            return;

        ability.IsActive = value;
    }
}

[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp173.Scp173TeleportAbility), nameof(global::PlayerRoles.PlayableScps.Scp173.Scp173TeleportAbility.TryBlink))]
public static class Scp173BlinkingPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return ScpTranspilers.ReplaceCalls(
            instructions,
            method => method.Name == "TryGetTeleportPos",
            AccessTools.Method(typeof(Scp173BlinkingPatch), nameof(TryGetTeleportPos)),
            "Scp173Blinking",
            OpCodes.Ldarg_0);
    }

    public static bool TryGetTeleportPos(global::PlayerRoles.PlayableScps.Scp173.Scp173MovementModule module, float maxDis, out Vector3 position, out float distance, global::PlayerRoles.PlayableScps.Scp173.Scp173TeleportAbility ability)
    {
        if (!module.TryGetTeleportPos(maxDis, out position, out distance))
            return false;

        return Scp173AbilityEvents.RaiseBlinking(ability.Owner, position);
    }
}
#endif
#endif
