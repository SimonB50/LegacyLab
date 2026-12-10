using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using LegacyLab.API.Features;

namespace LegacyLab.API.Events.Patches.Scp;

/// <summary>
/// IL helpers for the SCP ability patches. Every helper logs an error and leaves the method unchanged when its anchor is
/// not found, so a game update degrades to a missing event instead of a broken ability.
/// </summary>
internal static class ScpTranspilers
{
    private static bool IsCall(CodeInstruction code, Func<MethodInfo, bool> match)
    {
        return (code.opcode == OpCodes.Call || code.opcode == OpCodes.Callvirt) && code.operand is MethodInfo method && match(method);
    }

    private static List<CodeInstruction> Fail(List<CodeInstruction> codes, string eventName)
    {
        ConsoleLogger.Error($"[HarmonyPatch] Failed to patch the {eventName} SCP event.");
        return codes;
    }

    /// <summary>
    /// v12+: inserts <c>loads...; call hook</c> right after the first NW <c>EventManager.ExecuteEvent</c> call. The hook
    /// takes the NW result (bool) followed by the loaded values and returns the combined result.
    /// </summary>
    /// <remarks>
    /// v14+ has no NW PluginAPI; the game raises a LabAPI event (<c>XEvents.OnX(args)</c>) and reads
    /// <c>args.IsAllowed</c>. The hook is inserted right after the first such <c>IsAllowed</c> read that follows a LabAPI
    /// event call, so it gets the LabAPI result.
    /// </remarks>
    internal static IEnumerable<CodeInstruction> ChainAfterExecuteEvent(IEnumerable<CodeInstruction> instructions, MethodInfo hook, string eventName, params OpCode[] loads)
    {
        List<CodeInstruction> codes = new(instructions);

#if SERVER_GE_14
        int raise = codes.FindIndex(code => IsCall(code, method => method.IsStatic && method.DeclaringType?.Namespace == "LabApi.Events.Handlers"));
        int call = raise < 0 ? -1 : codes.FindIndex(raise, code => IsCall(code, method => method.Name == "get_IsAllowed" && method.DeclaringType?.Namespace?.StartsWith("LabApi.Events.Arguments") == true));
#else
        int call = codes.FindIndex(code => IsCall(code, method => method.Name == "ExecuteEvent" && method.DeclaringType?.Name == "EventManager"));
#endif
        if (call < 0)
            return Fail(codes, eventName);

        List<CodeInstruction> inserted = new();
        foreach (OpCode load in loads)
            inserted.Add(new CodeInstruction(load));

        inserted.Add(new CodeInstruction(OpCodes.Call, hook));
        codes.InsertRange(call + 1, inserted);
        return codes;
    }

    /// <summary>
    /// Replaces every call matching <paramref name="match"/> with <c>loads...; call hook</c>. The hook takes the original
    /// call's stack arguments (instance first) followed by the loaded values, and returns what the original returns.
    /// </summary>
    internal static IEnumerable<CodeInstruction> ReplaceCalls(IEnumerable<CodeInstruction> instructions, Func<MethodInfo, bool> match, MethodInfo hook, string eventName, params OpCode[] loads)
    {
        List<CodeInstruction> codes = new(instructions);
        bool found = false;

        for (int i = 0; i < codes.Count; i++)
        {
            if (!IsCall(codes[i], match))
                continue;

            found = true;
            CodeInstruction replacement = new(OpCodes.Call, hook);
            replacement.labels.AddRange(codes[i].labels);
            replacement.blocks.AddRange(codes[i].blocks);
            codes[i] = replacement;

            foreach (OpCode load in loads)
            {
                codes.Insert(i, new CodeInstruction(load));
                i++;
            }
        }

        return found ? codes : Fail(codes, eventName);
    }

    /// <summary>
    /// Inserts <c>loads...; call guard; brtrue proceed; ret</c> at the start of the statement that follows the last
    /// <c>ret</c> before the last call matching <paramref name="anchor"/>, i.e. right after the game's last early return
    /// (its last check). The guard returns whether the method may continue.
    /// </summary>
    internal static IEnumerable<CodeInstruction> GuardAfterLastCheck(IEnumerable<CodeInstruction> instructions, ILGenerator generator, Func<MethodInfo, bool> anchor, MethodInfo guard, string eventName, params OpCode[] loads)
    {
        List<CodeInstruction> codes = new(instructions);

        int call = codes.FindLastIndex(code => IsCall(code, anchor));
        if (call < 0)
            return Fail(codes, eventName);

        int start = codes.FindLastIndex(call, code => code.opcode == OpCodes.Ret) + 1;
        if (start <= 0)
            return Fail(codes, eventName);

        Label proceed = generator.DefineLabel();
        List<CodeInstruction> inserted = new();
        foreach (OpCode load in loads)
            inserted.Add(new CodeInstruction(load));

        inserted[0].labels.AddRange(codes[start].labels);
        codes[start].labels.Clear();
        codes[start].labels.Add(proceed);

        inserted.Add(new CodeInstruction(OpCodes.Call, guard));
        inserted.Add(new CodeInstruction(OpCodes.Brtrue, proceed));
        inserted.Add(new CodeInstruction(OpCodes.Ret));
        codes.InsertRange(start, inserted);
        return codes;
    }
}
