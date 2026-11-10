using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Features;

using UnityEngine;

#if SERVER_LE_8
using UnityEngine.Networking;
#elif SERVER_GE_9
using Mirror;
#endif

#if SERVER_GE_12
using PlayerRoles.FirstPersonControl;
using PlayerRoles.FirstPersonControl.NetworkMessages;
#endif

namespace LegacyLab.API.Events.Patches.Player;

#if SERVER_LE_6
[HarmonyPatch(typeof(PlyMovementSync), "CmdSyncData")]
#elif SERVER_GE_7 && SERVER_LE_8
[HarmonyPatch(typeof(PlayerPositionManager), nameof(PlayerPositionManager.CallTargetTransmit))]
#elif SERVER_GE_9 && SERVER_LE_11
[HarmonyPatch(typeof(PlayerPositionManager), "TransmitData")]
#elif SERVER_GE_12
[HarmonyPatch(typeof(FpcServerPositionDistributor), "GetNewSyncData")]
#endif
public static class TransmittingPositionPatch
{
    private static readonly TransmittingPositionEventArgs ReusableArgs =
        new(null, null, Vector3.zero, 0f, false);

#if SERVER_LE_6
    // v5-v6 have no per-receiver position broadcast: position, rotation and rotX are SyncVars of PlyMovementSync,
    // which UNet sends to all ready observers at most every GetNetworkSendInterval() (0.1 s). To give receivers
    // different values the patch suppresses that broadcast (clears the dirty bits after CmdSyncData) and sends each
    // observer its own UpdateVars instead - but only while some receiver actually gets different data, and at the
    // game's send interval rather than on every movement packet (clients send ~44 per second; doing it per packet
    // flooded the connections and broke joins, RPCs and the lobby on v5).
    private static readonly Dictionary<PlyMovementSync, TargetState> States = new();

    private static readonly List<ReceiverData> Receivers = new();

    /// <summary>
    /// Forgets the per-player state. Called when a new round starts.
    /// </summary>
    internal static void ClearCache() => States.Clear();

    public static void Postfix(PlyMovementSync __instance)
    {
        if (__instance == null || (!PlayerEvents.HasTransmittingPositionSubscribers && !Features.Wrappers.Player.HasVisibilityOverrides))
            return;

        Features.Wrappers.Player target = Features.Wrappers.Player.Get(__instance.gameObject);
        bool hasSubscribers = PlayerEvents.HasTransmittingPositionSubscribers;
        NetworkIdentity identity = target?.NetworkIdentity;
        if (identity == null || (!hasSubscribers && !target.IsHiddenFromAny))
        {
            if (identity == null || !States.TryGetValue(__instance, out TargetState stale) || !stale.Overriding)
                return;

            // Overrides just ended: send the real values once and hand the broadcast back to the game.
            stale.Overriding = false;
            stale.LastSend = 0f;
        }

        if (!States.TryGetValue(__instance, out TargetState state))
        {
            state = new TargetState();
            States[__instance] = state;
        }

        float now = Time.unscaledTime;
        if (now - state.LastSend < Mathf.Max(0.02f, __instance.GetNetworkSendInterval()))
        {
            // Between sends keep the game's broadcast suppressed while overriding; the next send carries the latest values.
            if (state.Overriding)
                __instance.ClearAllDirtyBits();

            return;
        }

        state.LastSend = now;

        Vector3 realPos = __instance.position;
        float realRot = __instance.rotation;
        float realRotX = __instance.rotX;

        Receivers.Clear();
        bool anyOverride = false;
        foreach (Features.Wrappers.Player receiver in Features.Wrappers.Player.List)
        {
            if (receiver == null || receiver == target || receiver.IsHost)
                continue;

            NetworkConnection conn = receiver.Connection;
            if (conn == null || !conn.isReady || !NetworkHelper.IsObserver(identity, conn))
                continue;

            bool gameHidden = realPos.y >= 2000f;
            bool isHidden = gameHidden || target.IsHiddenFrom(receiver);
            Vector3 pos = realPos;
            float rot = realRot;

            if (hasSubscribers)
            {
                ReusableArgs.Reset(target, receiver, pos, rot, isHidden);
                PlayerEvents.OnTransmittingPosition(ReusableArgs);
                isHidden = ReusableArgs.IsInvisible;
                pos = ReusableArgs.Position;
                rot = ReusableArgs.RotationHorizontal;
            }

            ReceiverData data = new(receiver, isHidden, pos, rot);
            Receivers.Add(data);
            if ((isHidden && !gameHidden) || (!isHidden && (pos != realPos || rot != realRot)))
                anyOverride = true;
        }

        if (!anyOverride)
        {
            // Everyone gets the real values: leave the dirty bits to the game's own broadcast.
            if (state.Overriding)
            {
                state.Overriding = false;
                __instance.SetDirtyBit(7U);
            }

            return;
        }

        state.Overriding = true;
        try
        {
            foreach (ReceiverData data in Receivers)
            {
                __instance.rotation = data.IsHidden ? 0f : data.Rotation;
                __instance.position = data.IsHidden ? Vector3.up * 6000f : data.Position;
                __instance.rotX = data.IsHidden ? 0f : realRotX;
                NetworkHelper.SendUpdateVarsMessage(identity, __instance, data.Receiver, 7U);
            }
        }
        finally
        {
            __instance.rotation = realRot;
            __instance.position = realPos;
            __instance.rotX = realRotX;
            __instance.ClearAllDirtyBits();
            Receivers.Clear();
        }
    }

    private sealed class TargetState
    {
        public float LastSend { get; set; }

        public bool Overriding { get; set; }
    }

    private readonly struct ReceiverData
    {
        public ReceiverData(Features.Wrappers.Player receiver, bool isHidden, Vector3 position, float rotation)
        {
            Receiver = receiver;
            IsHidden = isHidden;
            Position = position;
            Rotation = rotation;
        }

        public Features.Wrappers.Player Receiver { get; }

        public bool IsHidden { get; }

        public Vector3 Position { get; }

        public float Rotation { get; }
    }
#elif SERVER_GE_7 && SERVER_LE_8
    // Called once per receiver per transmit tick: resolve the receiver from a map instead of scanning all players.
    private static readonly Dictionary<NetworkConnection, Features.Wrappers.Player> ReceiversByConnection = new();

    /// <summary>
    /// Forgets the connection map. Called when a new round starts.
    /// </summary>
    internal static void ClearCache() => ReceiversByConnection.Clear();

    public static void Prefix(NetworkConnection conn, PlayerPositionData[] data)
    {
        if (conn == null || data == null || (!PlayerEvents.HasTransmittingPositionSubscribers && !Features.Wrappers.Player.HasVisibilityOverrides))
            return;

        Features.Wrappers.Player receiver = GetReceiver(conn);
        if (receiver == null)
            return;

        bool hasSubscribers = PlayerEvents.HasTransmittingPositionSubscribers;
        for (int i = 0; i < data.Length; i++)
        {
            Features.Wrappers.Player target = Features.Wrappers.Player.Get(data[i].playerID);
            if (target == null || target == receiver)
                continue;

            bool isHidden = data[i].position.y >= 5000f || target.IsHiddenFrom(receiver);
            Vector3 pos = isHidden ? target.Position : data[i].position;
            float rot = data[i].rotation;

            if (hasSubscribers)
            {
                ReusableArgs.Reset(target, receiver, pos, rot, isHidden);
                PlayerEvents.OnTransmittingPosition(ReusableArgs);
                isHidden = ReusableArgs.IsInvisible;
                pos = ReusableArgs.Position;
                rot = ReusableArgs.RotationHorizontal;
            }

            data[i] = new PlayerPositionData
            {
                position = isHidden ? Vector3.up * 6000f : pos,
                rotation = isHidden ? 0f : rot,
                playerID = data[i].playerID,
            };
        }
    }

    private static Features.Wrappers.Player GetReceiver(NetworkConnection conn)
    {
        if (ReceiversByConnection.TryGetValue(conn, out Features.Wrappers.Player cached)
            && cached != null && cached.GameObject != null && cached.Connection == conn)
        {
            return cached;
        }

        foreach (Features.Wrappers.Player player in Features.Wrappers.Player.List)
        {
            if (player?.Connection == conn)
            {
                ReceiversByConnection[conn] = player;
                return player;
            }
        }

        ReceiversByConnection.Remove(conn);
        return null;
    }
#elif SERVER_GE_9 && SERVER_LE_11
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo connGetter = AccessTools.PropertyGetter(typeof(NetworkIdentity), nameof(NetworkIdentity.connectionToClient));
        MethodInfo helper = AccessTools.Method(typeof(TransmittingPositionPatch), nameof(ProcessAndGetConnection));
        bool patched = false;

        foreach (CodeInstruction instruction in instructions)
        {
            if (!patched && connGetter != null && instruction.Calls(connGetter))
            {
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Call, helper);
                patched = true;
                continue;
            }

            yield return instruction;
        }

        if (!patched)
        {
            ConsoleLogger.Error("[HarmonyPatch] Failed to patch PlayerPositionManager.TransmitData for TransmittingPosition.");
        }
    }

    public static NetworkConnection ProcessAndGetConnection(NetworkIdentity receiverIdentity, PlayerPositionManager manager)
    {
        if (receiverIdentity == null)
            return null;

        NetworkConnection conn = receiverIdentity.connectionToClient;
        if (manager == null || (!PlayerEvents.HasTransmittingPositionSubscribers && !Features.Wrappers.Player.HasVisibilityOverrides))
            return conn;

        Features.Wrappers.Player receiver = Features.Wrappers.Player.Get(receiverIdentity.gameObject);
        if (receiver == null)
            return conn;

        // Called for every receiver on every transmit tick: read the (publicized) fields directly, no reflection.
#if SERVER_IS_9
        PlayerPositionData[] buffer = manager.transmitBuffer;
        int usedData = manager.usedData;
#else
        PlayerPositionData[] buffer = manager._transmitBuffer;
        int usedData = manager._usedData;
#endif
        if (buffer == null)
            return conn;

        bool hasSubscribers = PlayerEvents.HasTransmittingPositionSubscribers;

        for (int i = 0; i < usedData && i < buffer.Length; i++)
        {
            Features.Wrappers.Player target = Features.Wrappers.Player.Get(buffer[i].playerID);
            if (target == null || target == receiver)
                continue;

            bool isHidden = buffer[i].position.y >= 5000f || target.IsHiddenFrom(receiver);
            Vector3 pos = isHidden ? target.Position : buffer[i].position;
            float rot = buffer[i].rotation;

            if (hasSubscribers)
            {
                ReusableArgs.Reset(target, receiver, pos, rot, isHidden);
                PlayerEvents.OnTransmittingPosition(ReusableArgs);
                isHidden = ReusableArgs.IsInvisible;
                pos = ReusableArgs.Position;
                rot = ReusableArgs.RotationHorizontal;
            }

#if SERVER_IS_9
            buffer[i] = new PlayerPositionData(isHidden ? Vector3.up * 6000f : pos, isHidden ? 0f : rot, buffer[i].playerID, buffer[i].uses268);
#else
            buffer[i] = new PlayerPositionData(isHidden ? Vector3.up * 6000f : pos, isHidden ? 0f : rot, buffer[i].playerID);
#endif
        }

        return conn;
    }
#elif SERVER_GE_12
    public static void Prefix(ReferenceHub receiver, ReferenceHub target, FirstPersonMovementModule fpmm, ref bool isInvisible)
    {
        if (receiver == null || target == null || (!PlayerEvents.HasTransmittingPositionSubscribers && !Features.Wrappers.Player.HasVisibilityOverrides))
            return;

        Features.Wrappers.Player targetPlayer = Features.Wrappers.Player.Get(target);
        Features.Wrappers.Player receiverPlayer = Features.Wrappers.Player.Get(receiver);
        if (targetPlayer == null || receiverPlayer == null)
            return;

        if (targetPlayer.IsHiddenFrom(receiverPlayer))
            isInvisible = true;

        if (PlayerEvents.HasTransmittingPositionSubscribers)
        {
            ReusableArgs.Reset(
                targetPlayer,
                receiverPlayer,
                targetPlayer.Position,
                targetPlayer.Rotation.eulerAngles.y,
                isInvisible);
            PlayerEvents.OnTransmittingPosition(ReusableArgs);
            isInvisible = ReusableArgs.IsInvisible;
        }
    }
#endif
}
