#if SERVER_GE_9
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Features;

using LiteNetLib;
using LiteNetLib.Utils;

namespace LegacyLab.API.Events.Patches.Player;

/// <summary>
/// Raises <see cref="PlayerEvents.PlayerPreAuthenticating"/> (v9+) right before each <c>request.Accept()</c> of
/// <c>CustomLiteNetLib4MirrorTransport.ProcessConnectionRequest</c>, i.e. after every check of the game (and of the NW
/// plugin API on v12+) passed. Every version has two accept sites: the first for <c>online_mode: false</c> (no user
/// id), the second after token verification, where the user id has just been stored in <c>UserIds</c>.
/// </summary>
[HarmonyPatch(typeof(CustomLiteNetLib4MirrorTransport), nameof(CustomLiteNetLib4MirrorTransport.ProcessConnectionRequest))]
public static class PreAuthenticatingPatch
{
#if SERVER_GE_14
    // v14's NetDataWriter.Put also has Span overloads; System.Span lives in Unity's mscorlib, which net48 code cannot
    // reference, so the overloads are bound once here instead of letting the compiler pick one.
    private static readonly Action<NetDataWriter, byte> PutByte = AccessTools.MethodDelegate<Action<NetDataWriter, byte>>(AccessTools.Method(typeof(NetDataWriter), "Put", new[] { typeof(byte) }));

    private static readonly Action<NetDataWriter, long> PutLong = AccessTools.MethodDelegate<Action<NetDataWriter, long>>(AccessTools.Method(typeof(NetDataWriter), "Put", new[] { typeof(long) }));

    private static readonly Action<NetDataWriter, string> PutString = AccessTools.MethodDelegate<Action<NetDataWriter, string>>(AccessTools.Method(typeof(NetDataWriter), "Put", new[] { typeof(string) }));
#else
    private static void PutByte(NetDataWriter writer, byte value) => writer.Put(value);

    private static void PutLong(NetDataWriter writer, long value) => writer.Put(value);

    private static void PutString(NetDataWriter writer, string value) => writer.Put(value);
#endif

    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        List<CodeInstruction> codes = new(instructions);
        MethodInfo accept = AccessTools.Method(typeof(ConnectionRequest), nameof(ConnectionRequest.Accept));

        List<int> sites = new();
        for (int i = 1; i < codes.Count; i++)
        {
            if (codes[i].Calls(accept))
                sites.Add(i);
        }

        int ret = codes.FindLastIndex(code => code.opcode == OpCodes.Ret);
        if (sites.Count != 2 || ret < 0 || sites.Exists(i => !codes[i - 1].IsLdarg(1)))
        {
            ConsoleLogger.Error($"[HarmonyPatch] Failed to patch the PlayerPreAuthenticating event ({sites.Count} accept site(s)).");
            return codes;
        }

        Label end = generator.DefineLabel();
        codes[ret].labels.Add(end);

        // Back to front, so the indices of the earlier site stay valid.
        for (int s = sites.Count - 1; s >= 0; s--)
        {
            int start = sites[s] - 1;
            Label proceed = generator.DefineLabel();

            CodeInstruction first = new CodeInstruction(OpCodes.Ldarg_1).MoveLabelsFrom(codes[start]).MoveBlocksFrom(codes[start]);
            codes[start].labels.Add(proceed);

            codes.InsertRange(start, new[]
            {
                first,
                new CodeInstruction(s == 0 ? OpCodes.Ldc_I4_0 : OpCodes.Ldc_I4_1),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(PreAuthenticatingPatch), nameof(Allow))),
                new CodeInstruction(OpCodes.Brtrue, proceed),

                // Inside the method's try blocks: leave to the final ret instead of returning.
                new CodeInstruction(OpCodes.Leave, end),
            });
        }

        return codes;
    }

    /// <summary>
    /// Raises the event for a connection the game is about to accept.
    /// </summary>
    /// <returns><see langword="true"/> to accept; otherwise the request has been rejected.</returns>
    public static bool Allow(ConnectionRequest request, bool authenticated)
    {
        if (!PlayerEvents.HasPreAuthenticatingSubscribers || request == null)
            return true;

        PlayerPreAuthenticatingEventArgs ev;
        try
        {
            string userId = authenticated && CustomLiteNetLib4MirrorTransport.UserIds.TryGetValue(request.RemoteEndPoint, out PreauthItem item)
                ? item.UserId
                : null;

            ev = new PlayerPreAuthenticatingEventArgs(userId, request.RemoteEndPoint.Address.ToString(), authenticated, request);
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[PreAuthenticating] Failed to read the connection request: {e.Message}");
            return true;
        }

        PlayerEvents.OnPlayerPreAuthenticating(ev);
        if (ev.IsAllowed)
            return true;

        try
        {
            NetDataWriter writer = new();
            if (ev.BanExpiresAt.HasValue)
            {
                DateTime expires = ev.BanExpiresAt.Value;
                PutByte(writer, (byte)global::RejectionReason.Banned);
                PutLong(writer, expires.Kind == DateTimeKind.Local ? expires.ToUniversalTime().Ticks : expires.Ticks);
                PutString(writer, ev.RejectionReason ?? string.Empty);
            }
            else
            {
                PutByte(writer, (byte)global::RejectionReason.Custom);
                PutString(writer, ev.RejectionReason ?? string.Empty);
            }

            if (ev.IsForced)
                request.RejectForce(writer);
            else
                request.Reject(writer);

            ServerConsole.AddLog($"Incoming connection from {ev.UserId ?? "(no user id)"} ({request.RemoteEndPoint}) rejected by a plugin: {ev.RejectionReason}");
#if SERVER_GE_12
            CustomLiteNetLib4MirrorTransport.ResetIdleMode();
#endif
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[PreAuthenticating] Failed to reject {ev.IpAddress}: {e.Message}");
        }

        return false;
    }
}
#endif
