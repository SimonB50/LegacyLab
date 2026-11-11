#if SERVER_GE_12
using System.Collections.Generic;
using System.Reflection.Emit;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Scp;

using Mirror;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Scp;

// v12+: Scp939AmnesticCloudAbility turns TargetState on when the ability is ready (the wrapped setter); a cancelled
// attempt still gets the game's short "failed" cooldown.
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp939.Scp939AmnesticCloudAbility), nameof(global::PlayerRoles.PlayableScps.Scp939.Scp939AmnesticCloudAbility.ServerProcessCmd))]
public static class Scp939PlacingAmnesticCloudPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return ScpTranspilers.ReplaceCalls(
            instructions,
            method => method.Name == "set_TargetState",
            AccessTools.Method(typeof(Scp939PlacingAmnesticCloudPatch), nameof(SetTargetState)),
            "Scp939PlacingAmnesticCloud");
    }

    public static void SetTargetState(global::PlayerRoles.PlayableScps.Scp939.Scp939AmnesticCloudAbility ability, bool value)
    {
        if (value && !ability.TargetState)
        {
            PlayerWrapper player = PlayerWrapper.Get(ability.Owner);
            if (player != null)
            {
                var ev = new Scp939PlacingAmnesticCloudEventArgs(player);
                ScpEvents.OnScp939PlacingAmnesticCloud(ev);
                if (!ev.IsAllowed)
                    return;
            }
        }

        ability.TargetState = value;
    }
}

// v12+: the lunge command carries the hit player; the read is wrapped so a cancelled lunge reads as a miss (no damage).
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp939.Scp939LungeAbility), nameof(global::PlayerRoles.PlayableScps.Scp939.Scp939LungeAbility.ServerProcessCmd))]
public static class Scp939LungingPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return ScpTranspilers.ReplaceCalls(
            instructions,
            method => method.Name == "ReadReferenceHub",
            AccessTools.Method(typeof(Scp939LungingPatch), nameof(ReadReferenceHub)),
            "Scp939Lunging",
            OpCodes.Ldarg_0);
    }

    public static ReferenceHub ReadReferenceHub(NetworkReader reader, global::PlayerRoles.PlayableScps.Scp939.Scp939LungeAbility ability)
    {
        ReferenceHub target = global::Utils.Networking.ReferenceHubReaderWriter.ReadReferenceHub(reader);

        // The game drops the command when the lunge is neither triggered nor ready.
        if (ability.State != global::PlayerRoles.PlayableScps.Scp939.Scp939LungeState.Triggered && !ability.IsReady)
            return target;

        PlayerWrapper player = PlayerWrapper.Get(ability.Owner);
        if (player == null)
            return target;

        var ev = new Scp939LungingEventArgs(player, PlayerWrapper.Get(target));
        ScpEvents.OnScp939Lunging(ev);
        return ev.IsAllowed ? target : null;
    }
}

// v12+: Sense marks the target after a vision check; the event is inserted after that last check.
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp049.Scp049SenseAbility), nameof(global::PlayerRoles.PlayableScps.Scp049.Scp049SenseAbility.ServerProcessCmd))]
public static class Scp049UsingSensePatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        return ScpTranspilers.GuardAfterLastCheck(
            instructions,
            generator,
            method => method.Name == "set_HasTarget",
            AccessTools.Method(typeof(Scp049UsingSensePatch), nameof(OnSensing)),
            "Scp049UsingSense",
            OpCodes.Ldarg_0);
    }

    public static bool OnSensing(global::PlayerRoles.PlayableScps.Scp049.Scp049SenseAbility ability)
    {
        PlayerWrapper player = PlayerWrapper.Get(ability.Owner);
        PlayerWrapper target = PlayerWrapper.Get(ability.Target);
        if (player == null || target == null)
            return true;

        var ev = new Scp049UsingSenseEventArgs(player, target);
        ScpEvents.OnScp049UsingSense(ev);
        return ev.IsAllowed;
    }
}

[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp049.Scp049CallAbility), nameof(global::PlayerRoles.PlayableScps.Scp049.Scp049CallAbility.ServerProcessCmd))]
public static class Scp049UsingCallPatch
{
    public static bool Prefix(global::PlayerRoles.PlayableScps.Scp049.Scp049CallAbility __instance)
    {
        if (__instance == null || __instance._serverTriggered || !__instance.Cooldown.IsReady)
            return true;

        PlayerWrapper player = PlayerWrapper.Get(__instance.Owner);
        if (player == null)
            return true;

        var ev = new Scp049UsingCallEventArgs(player);
        ScpEvents.OnScp049UsingCall(ev);
        return ev.IsAllowed;
    }
}
#endif
