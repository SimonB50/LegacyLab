using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using MistakenLab.API.Features;

namespace MistakenLab.API.Events.Patches.Server;

[HarmonyPatch]
public static class WaitingForPlayersPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
#if SERVER_IS_5 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12
        MethodInfo originalInit = AccessTools.Method(typeof(CharacterClassManager), nameof(CharacterClassManager.Init));
        return AccessTools.EnumeratorMoveNext(originalInit);
#elif SERVER_IS_6
        MethodInfo originalInit = AccessTools.Method(typeof(CharacterClassManager), nameof(CharacterClassManager._Init));
        return AccessTools.EnumeratorMoveNext(originalInit);
#elif SERVER_IS_13
        return AccessTools.Method(typeof(CharacterClassManager), nameof(CharacterClassManager.Start));
#endif
    }

    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        bool injected = false;
        foreach (CodeInstruction instruction in instructions)
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            if (!injected && instruction.opcode == OpCodes.Ldstr && instruction.operand is string str && str == "Waiting for players..")
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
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
        ConsoleLogger.Info("We are so back!");

        // Cache clear??
        Features.Wrappers.Player.Initialize();
        Features.Wrappers.Door.ClearCache();
        Features.Wrappers.Warhead.OnWaitingForPlayers();
        Features.Wrappers.Decontamination.OnWaitingForPlayers();
        Features.Wrappers.Round.OnWaitingForPlayers();
        ServerEvents.OnWaitingForPlayers();
        RoundEvents.OnWaitingForPlayers();
    }
}
