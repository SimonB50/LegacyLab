#if SERVER_LE_8
using System;
#endif
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using LegacyLab.API.Features;

namespace LegacyLab.API.Events.Patches.Server;

[HarmonyPatch]
public static class WaitingForPlayersPatch
{
#if SERVER_LE_8
    private static FieldInfo pcField;
    private static FieldInfo timeLeftField;
    private static FieldInfo mostPlayersField;
#endif

    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
#if SERVER_IS_5 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12
        MethodInfo originalInit = AccessTools.Method(typeof(CharacterClassManager), nameof(CharacterClassManager.Init));
        MethodBase moveNext = AccessTools.EnumeratorMoveNext(originalInit);
#elif SERVER_IS_6
        MethodInfo originalInit = AccessTools.Method(typeof(CharacterClassManager), nameof(CharacterClassManager._Init));
        MethodBase moveNext = AccessTools.EnumeratorMoveNext(originalInit);
#elif SERVER_IS_13
        return AccessTools.Method(typeof(CharacterClassManager), nameof(CharacterClassManager.Start));
#endif
#if SERVER_LE_8
        if (moveNext?.DeclaringType != null)
        {
            pcField = AccessTools.Field(moveNext.DeclaringType, "$PC");
            foreach (FieldInfo field in AccessTools.GetDeclaredFields(moveNext.DeclaringType))
            {
                if (field.Name.StartsWith("<timeLeft>", StringComparison.Ordinal))
                {
                    timeLeftField = field;
                }
                else if (field.Name.StartsWith("<mostPlayersSoFar>", StringComparison.Ordinal))
                {
                    mostPlayersField = field;
                }
            }
        }
#endif
#if SERVER_LE_12
        return moveNext;
#endif
    }

#if SERVER_LE_8
    [HarmonyPrefix]
    public static void Prefix(object __instance)
    {
        if (Features.Wrappers.Round.LobbyLock &&
            pcField != null &&
            timeLeftField != null &&
            mostPlayersField != null &&
            (int)pcField.GetValue(__instance) == 3 &&
            RoundStart.singleton != null &&
            RoundStart.singleton.info != "started")
        {
            timeLeftField.SetValue(__instance, 21);
            mostPlayersField.SetValue(__instance, int.MaxValue);
        }
    }

    [HarmonyPostfix]
    public static void Postfix(object __instance)
    {
        if (Features.Wrappers.Round.LobbyLock &&
            pcField != null &&
            timeLeftField != null &&
            mostPlayersField != null &&
            (int)pcField.GetValue(__instance) == 3 &&
            RoundStart.singleton != null &&
            RoundStart.singleton.info != "started")
        {
            int currentPlayers = PlayerManager.singleton != null && PlayerManager.singleton.players != null
                ? Math.Max(1, PlayerManager.singleton.players.Length)
                : 1;
            timeLeftField.SetValue(__instance, 20);
            mostPlayersField.SetValue(__instance, currentPlayers);
        }
    }
#endif

    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        bool injected = false;
        foreach (CodeInstruction instruction in instructions)
        {
#if SERVER_LE_9
            if (!injected && instruction.opcode == OpCodes.Ldstr && instruction.operand is string str && str == "Waiting for players..")
#elif SERVER_GE_10
            if (!injected && instruction.opcode == OpCodes.Ldstr && instruction.operand is string str && str == "Waiting for players...")
#endif
            {
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(WaitingForPlayersPatch), nameof(OnWaitingForPlayers)));
                injected = true;
            }

            yield return instruction;
        }

        if (!injected)
        {
            ConsoleLogger.Error("[HarmonyPatch] Failed to patch WaitingForPlayers server event.");
        }
    }

    public static void OnWaitingForPlayers()
    {
        // Reset per-round wrapper caches before plugins observe the new round.
        Features.Wrappers.Player.Initialize();
        Features.Wrappers.Door.ClearCache();
        Features.Wrappers.Elevator.ClearCache();
        Features.Wrappers.TeslaGate.ClearCache();
        Features.Wrappers.Room.ClearCache();
        Features.Wrappers.Locker.ClearCache();
        Features.Wrappers.Generator.ClearCache();
        Features.Wrappers.Ragdoll.ClearCache();
        Features.Wrappers.Dummy.ClearCache();
        Features.Wrappers.Warhead.OnWaitingForPlayers();
        Features.Wrappers.Decontamination.OnWaitingForPlayers();
        Features.Wrappers.Scp914.OnWaitingForPlayers();
        Features.Wrappers.Round.OnWaitingForPlayers();
        Player.SyncingPositionState.Clear();
#if SERVER_LE_8
        NetworkHelper.ClearCache();
#endif
#if SERVER_LE_8
        Player.TransmittingPositionPatch.ClearCache();
#endif
        ServerEvents.OnWaitingForPlayers();
        RoundEvents.OnWaitingForPlayers();
    }
}
