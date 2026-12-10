using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Features;

using UnityEngine;

#if SERVER_GE_9
using Mirror;
#else
using UnityEngine.Networking;
#endif

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Player;

internal static class PocketDimensionEvents
{
    /// <returns>Whether SCP-106's attack may proceed.</returns>
    internal static bool RaiseEntering(PlayerWrapper player, PlayerWrapper scp106)
    {
        if (player == null)
            return true;

        var ev = new PlayerEnteringPocketDimensionEventArgs(player, scp106);
        PlayerEvents.OnEnteringPocketDimension(ev);
        return ev.IsAllowed;
    }

    /// <returns>Whether the player may leave the pocket dimension.</returns>
    internal static bool RaiseEscaping(PlayerWrapper player)
    {
        if (player == null)
            return true;

        var ev = new PlayerEscapingPocketDimensionEventArgs(player);
        PlayerEvents.OnEscapingPocketDimension(ev);
        return ev.IsAllowed;
    }

    /// <returns>Whether the player may be killed by the pocket dimension.</returns>
    internal static bool RaiseFailingEscape(PlayerWrapper player)
    {
        if (player == null)
            return true;

        var ev = new PlayerFailingEscapePocketDimensionEventArgs(player);
        PlayerEvents.OnFailingEscapePocketDimension(ev);
        return ev.IsAllowed;
    }
}

#if SERVER_LE_11
// v5-v11: Scp106PlayerScript.CmdMovePlayer(ply, time) is SCP-106's attack (v9-v10: body in CallCmdMovePlayer, v11 in
// UserCode_CmdMovePlayer). Every version first runs its checks and then places blood with RpcPlaceBlood, so a check is
// inserted right before that first statement: the game's own validation stays authoritative.
#if SERVER_LE_8
[HarmonyPatch(typeof(Scp106PlayerScript), "CmdMovePlayer")]
#elif SERVER_LE_10
[HarmonyPatch(typeof(Scp106PlayerScript), nameof(Scp106PlayerScript.CallCmdMovePlayer))]
#else
[HarmonyPatch(typeof(Scp106PlayerScript), nameof(Scp106PlayerScript.UserCode_CmdMovePlayer))]
#endif
public static class EnteringPocketDimensionPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        List<CodeInstruction> codes = new(instructions);

        int call = codes.FindIndex(code =>
            (code.opcode == OpCodes.Call || code.opcode == OpCodes.Callvirt)
            && code.operand is MethodInfo method
            && method.Name.EndsWith("RpcPlaceBlood"));

        // The statement starts with the first `ldarg.0` (this) before the call; its arguments only load `ply` (ldarg.1).
        int start = call;
        while (start > 0 && codes[start].opcode != OpCodes.Ldarg_0)
            start--;

        if (call < 0 || codes[start].opcode != OpCodes.Ldarg_0)
        {
            ConsoleLogger.Error("[HarmonyPatch] Failed to patch the EnteringPocketDimension player event.");
            return codes;
        }

        Label proceed = generator.DefineLabel();
        CodeInstruction first = new(OpCodes.Ldarg_0);
        first.labels.AddRange(codes[start].labels);
        codes[start].labels.Clear();
        codes[start].labels.Add(proceed);

        codes.InsertRange(start, new[]
        {
            first,
            new CodeInstruction(OpCodes.Ldarg_1),
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EnteringPocketDimensionPatch), nameof(OnAttack))),
            new CodeInstruction(OpCodes.Brtrue, proceed),
            new CodeInstruction(OpCodes.Ret),
        });

        return codes;
    }

    public static bool OnAttack(Scp106PlayerScript scp106, GameObject target)
    {
        // While SCP-106 is recontained its attack kills instead of teleporting.
#if SERVER_LE_9
        if (Scp106PlayerScript.blastDoor != null && Scp106PlayerScript.blastDoor.isClosed)
#else
        if (Scp106PlayerScript._blastDoor != null && Scp106PlayerScript._blastDoor.isClosed)
#endif
        {
            return true;
        }

        return PocketDimensionEvents.RaiseEntering(PlayerWrapper.Get(target), PlayerWrapper.Get(scp106.gameObject));
    }
}
#else
// v12+: Scp106Attack.ServerShoot raises the NW Scp106TeleportPlayer event right before teleporting the target (v13: only
// for the hit that teleports); the LegacyLab event is chained after it, so both see the same validated attack.
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp106.Scp106Attack), nameof(global::PlayerRoles.PlayableScps.Scp106.Scp106Attack.ServerShoot))]
public static class EnteringPocketDimensionPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
#if SERVER_GE_14
        // v14: LabApi's Scp106Events.OnTeleportingPlayer, then its IsAllowed read.
        return Scp.ScpTranspilers.ChainAfterExecuteEvent(instructions, AccessTools.Method(typeof(EnteringPocketDimensionPatch), nameof(OnTeleporting)), "EnteringPocketDimension", OpCodes.Ldarg_0);
#else
        List<CodeInstruction> codes = new(instructions);

        int call = codes.FindIndex(code =>
            code.opcode == OpCodes.Call
            && code.operand is MethodInfo method
            && method.Name == "ExecuteEvent"
            && method.DeclaringType?.Name == "EventManager");

        if (call < 0)
        {
            ConsoleLogger.Error("[HarmonyPatch] Failed to patch the EnteringPocketDimension player event.");
            return codes;
        }

        codes.InsertRange(call + 1, new[]
        {
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EnteringPocketDimensionPatch), nameof(OnTeleporting))),
        });

        return codes;
#endif
    }

    public static bool OnTeleporting(bool allowed, global::PlayerRoles.PlayableScps.Scp106.Scp106Attack attack)
    {
        if (!allowed)
            return false;

        return PocketDimensionEvents.RaiseEntering(PlayerWrapper.Get(attack._targetHub), PlayerWrapper.Get(attack.Owner));
    }
}
#endif

#if SERVER_GE_6
// v6+: PocketDimensionTeleport.OnTriggerEnter runs on the server when something touches a pocket dimension exit
// (v5 handles it on the client). The game's decision (escape / death) is replayed to pick the event. `other` is the
// Collider, taken as Component because UnityEngine.PhysicsModule is not referenced.
[HarmonyPatch(typeof(PocketDimensionTeleport), "OnTriggerEnter")]
public static class PocketDimensionExitPatch
{
    public static bool Prefix(PocketDimensionTeleport __instance, Component other)
    {
        if (__instance == null || other == null || !NetworkServer.active)
            return true;

        NetworkIdentity identity = other.GetComponent<NetworkIdentity>();
        if (identity == null)
            return true;

#if SERVER_LE_10
        // Only players: Player.Get would otherwise wrap any networked object touching the trigger.
        if (other.GetComponent<CharacterClassManager>() == null)
            return true;

        PlayerWrapper player = PlayerWrapper.Get(other.gameObject);
#if SERVER_LE_9
        bool contained = UnityEngine.Object.FindObjectOfType<BlastDoor>() is BlastDoor door && door.isClosed;
#else
        bool contained = BlastDoor.OneDoor != null && BlastDoor.OneDoor.isClosed;
#endif

        if (__instance.type == PocketDimensionTeleport.PDTeleportType.Killer || contained)
            return PocketDimensionEvents.RaiseFailingEscape(player);

        if (__instance.type == PocketDimensionTeleport.PDTeleportType.Exit)
            return PocketDimensionEvents.RaiseEscaping(player);

        return true;
#elif SERVER_IS_11
        if (!ReferenceHub.TryGetHubNetID(identity.netId, out ReferenceHub hub))
            return true;

        PlayerWrapper player = PlayerWrapper.Get(hub);
        if (hub.characterClassManager.GodMode || PocketDimensionTeleport.DebugBool || __instance._type == PocketDimensionTeleport.PDTeleportType.Exit)
            return PocketDimensionEvents.RaiseEscaping(player);

        if (__instance._type == PocketDimensionTeleport.PDTeleportType.Killer || (BlastDoor.OneDoor != null && BlastDoor.OneDoor.isClosed))
            return PocketDimensionEvents.RaiseFailingEscape(player);

        return true;
#else
        if (!ReferenceHub.TryGetHubNetID(identity.netId, out ReferenceHub hub) || hub.roleManager.CurrentRole.ActiveTime < 1f)
            return true;

        PlayerWrapper player = PlayerWrapper.Get(hub);
        if ((__instance._type != PocketDimensionTeleport.PDTeleportType.Killer && !AlphaWarheadController.Detonated) || PocketDimensionTeleport.DebugBool)
        {
            if ((__instance._type == PocketDimensionTeleport.PDTeleportType.Exit || PocketDimensionTeleport.DebugBool)
                && hub.roleManager.CurrentRole is global::PlayerRoles.FirstPersonControl.IFpcRole)
            {
                return PocketDimensionEvents.RaiseEscaping(player);
            }

            return true;
        }

        return PocketDimensionEvents.RaiseFailingEscape(player);
#endif
    }
}
#endif
