using System;
using System.Collections.Generic;
using System.Reflection;

using HarmonyLib;

using UnityEngine;

#if SERVER_LE_8
using UnityEngine.Networking;
#elif SERVER_GE_9
using Mirror;
#endif

namespace LegacyLab.API.Features;

public static class NetworkHelper
{
    private static readonly MethodInfo SendSpawnMessageMethod =
        AccessTools.Method(typeof(NetworkServer), "SendSpawnMessage");

#if SERVER_LE_8
    private static readonly PropertyInfo NetworkServerInstanceProperty =
        AccessTools.Property(typeof(NetworkServer), "instance");

    private static readonly FieldInfo NetworkServerInstanceField =
        AccessTools.Field(typeof(NetworkServer), "s_Instance");
#endif

    public static void SendDestroyMessage(NetworkIdentity identity, Wrappers.Player receiver)
    {
        if (identity == null || receiver?.Connection == null || receiver.IsHost)
            return;

        if (receiver.NetworkIdentity != null && receiver.NetworkIdentity.netId == identity.netId)
            return;

#if SERVER_LE_8
        NetworkWriter writer = new();
        writer.StartMessage(1);
        writer.Write(identity.netId);
        writer.FinishMessage();
        receiver.Connection.SendWriter(writer, 0);
#elif SERVER_GE_9
        receiver.Connection.Send(new ObjectDestroyMessage { netId = identity.netId });
#endif
    }

    public static void SendDestroyMessage(NetworkIdentity identity, IEnumerable<Wrappers.Player> receivers)
    {
        if (identity == null || receivers == null)
            return;

        foreach (Wrappers.Player receiver in receivers)
        {
            SendDestroyMessage(identity, receiver);
        }
    }

    public static void SendSpawnMessage(NetworkIdentity identity, Wrappers.Player receiver)
    {
        if (identity == null || receiver?.Connection == null || receiver.IsHost || SendSpawnMessageMethod == null)
            return;

#if SERVER_LE_8
        if (SendSpawnMessageMethod.IsStatic)
        {
            SendSpawnMessageMethod.Invoke(null, new object[] { identity, receiver.Connection });
        }
        else
        {
            object serverInstance = NetworkServerInstanceProperty != null
                ? NetworkServerInstanceProperty.GetValue(null, null)
                : NetworkServerInstanceField?.GetValue(null);
            if (serverInstance != null)
            {
                SendSpawnMessageMethod.Invoke(serverInstance, new object[] { identity, receiver.Connection });
            }
        }
#elif SERVER_GE_9
        if (NetworkServer.active)
        {
            SendSpawnMessageMethod.Invoke(null, new object[] { identity, receiver.Connection });
        }
#endif
    }

    public static void SendSpawnMessage(NetworkIdentity identity, IEnumerable<Wrappers.Player> receivers)
    {
        if (identity == null || receivers == null)
            return;

        foreach (Wrappers.Player receiver in receivers)
        {
            SendSpawnMessage(identity, receiver);
        }
    }

    public static void ResyncNetworkIdentity(NetworkIdentity identity, Wrappers.Player receiver)
    {
        if (identity == null || receiver?.Connection == null || receiver.IsHost)
            return;

        if (receiver.NetworkIdentity == null || receiver.NetworkIdentity.netId != identity.netId)
        {
            SendDestroyMessage(identity, receiver);
        }

        SendSpawnMessage(identity, receiver);
    }

#if SERVER_LE_8
    // Hot path: TransmittingPosition calls SendUpdateVarsMessage for every receiver/target pair on every movement
    // tick while visibility overrides or subscribers exist, so it avoids reflection and per-call allocations.
    private static readonly AccessTools.FieldRef<NetworkBehaviour, uint> SyncVarDirtyBits =
        CreateDirtyBitsAccessor();

    private static readonly Dictionary<NetworkIdentity, NetworkBehaviour[]> BehavioursCache = new();

    private static readonly NetworkWriter SharedWriter = new();

    private static uint[] _savedDirtyBits = new uint[8];

    internal static uint GetSyncVarDirtyBits(NetworkBehaviour behaviour)
    {
        if (behaviour == null || SyncVarDirtyBits == null)
            return 0U;

        return SyncVarDirtyBits(behaviour);
    }

    internal static void SetSyncVarDirtyBits(NetworkBehaviour behaviour, uint dirtyBits)
    {
        if (behaviour == null)
            return;

        behaviour.ClearAllDirtyBits();
        if (dirtyBits != 0U && SyncVarDirtyBits != null)
            SyncVarDirtyBits(behaviour) = dirtyBits;
    }

    /// <summary>
    /// Forgets the cached NetworkBehaviour lists. Called when a new round starts (all player objects are recreated).
    /// </summary>
    internal static void ClearCache() => BehavioursCache.Clear();

    public static void SendUpdateVarsMessage(
        NetworkIdentity identity,
        NetworkBehaviour dirtyBehaviour,
        Wrappers.Player receiver,
        uint dirtyMask = uint.MaxValue)
    {
        if (identity == null || dirtyBehaviour == null || receiver?.Connection == null || receiver.IsHost)
            return;

        // Like the game's own NetworkIdentity.UNetUpdate (SendWriterToReady): only ready connections that observe the
        // object, on the behaviour's channel. Writing to a client that is still loading, or always on channel 0,
        // queues up the reliable channel and the client loses spawns and RPCs (black screen on join, verified on v5).
        NetworkConnection connection = receiver.Connection;
        if (!connection.isReady || !IsObserver(identity, connection))
            return;

        if (!BehavioursCache.TryGetValue(identity, out NetworkBehaviour[] behaviours))
        {
            behaviours = identity.GetComponents<NetworkBehaviour>();
            BehavioursCache[identity] = behaviours;
        }

        if (_savedDirtyBits.Length < behaviours.Length)
            _savedDirtyBits = new uint[behaviours.Length];

        uint[] savedDirtyBits = _savedDirtyBits;
        for (int i = 0; i < behaviours.Length; i++)
            savedDirtyBits[i] = behaviours[i] != null ? GetSyncVarDirtyBits(behaviours[i]) : 0U;

        try
        {
            // StartMessage rewinds the writer and SendWriter copies the bytes, so one writer can be reused.
            NetworkWriter writer = SharedWriter;
            writer.StartMessage(8);
            writer.Write(identity.netId);
            for (int i = 0; i < behaviours.Length; i++)
            {
                NetworkBehaviour comp = behaviours[i];
                if (comp == null)
                    continue;

                SetSyncVarDirtyBits(comp, comp == dirtyBehaviour ? dirtyMask : 0U);
                comp.OnSerialize(writer, false);
            }

            writer.FinishMessage();
            connection.SendWriter(writer, dirtyBehaviour.GetNetworkChannel());
        }
        finally
        {
            for (int i = 0; i < behaviours.Length; i++)
            {
                NetworkBehaviour comp = behaviours[i];
                if (comp != null)
                    SetSyncVarDirtyBits(comp, savedDirtyBits[i]);
            }
        }
    }

    /// <summary>
    /// Whether <paramref name="connection"/> has <paramref name="identity"/> spawned (is one of its observers).
    /// </summary>
    internal static bool IsObserver(NetworkIdentity identity, NetworkConnection connection)
    {
        var observers = identity.observers;
        if (observers == null)
            return false;

        for (int i = 0; i < observers.Count; i++)
        {
            if (observers[i] == connection)
                return true;
        }

        return false;
    }

    private static AccessTools.FieldRef<NetworkBehaviour, uint> CreateDirtyBitsAccessor()
    {
        try
        {
            return AccessTools.FieldRefAccess<NetworkBehaviour, uint>("m_SyncVarDirtyBits");
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[NetworkHelper] Cannot access NetworkBehaviour.m_SyncVarDirtyBits: {e.Message}");
            return null;
        }
    }
#endif

    public static void SendFakeSyncVars(
        NetworkIdentity identity,
        NetworkBehaviour behaviour,
        Action applyFakeState,
        Action restoreRealState,
        Wrappers.Player receiver,
        uint dirtyMask = uint.MaxValue)
    {
        if (identity == null || behaviour == null || applyFakeState == null || restoreRealState == null || receiver?.Connection == null || receiver.IsHost)
            return;

#if SERVER_LE_8
        uint savedDirtyBits = GetSyncVarDirtyBits(behaviour);
        try
        {
            applyFakeState();
            SendUpdateVarsMessage(identity, behaviour, receiver, dirtyMask);
        }
        finally
        {
            restoreRealState();
            SetSyncVarDirtyBits(behaviour, savedDirtyBits);
        }
#else
#if SERVER_GE_13
        // A targeted state update with just the given SyncVars, like a regular Mirror delta. Re-sending the spawn
        // message instead makes the client re-initialize an object it already has.
        if (dirtyMask != uint.MaxValue)
        {
            try
            {
                applyFakeState();
                SendSyncVarDelta(identity, behaviour, dirtyMask, receiver);
            }
            finally
            {
                restoreRealState();
            }

            return;
        }
#endif
        try
        {
            applyFakeState();
            SendSpawnMessage(identity, receiver);
        }
        finally
        {
            restoreRealState();
        }
#endif
    }

#if SERVER_GE_13
    /// <summary>
    /// Sends <paramref name="receiver"/> an <see cref="EntityStateMessage"/> containing only the SyncVars of
    /// <paramref name="behaviour"/> selected by <paramref name="dirtyMask"/> (bits as in the component's generated
    /// <c>SerializeSyncVars</c>), using their current values. The component's real dirty bits are preserved.
    /// </summary>
    private static void SendSyncVarDelta(NetworkIdentity identity, NetworkBehaviour behaviour, uint dirtyMask, Wrappers.Player receiver)
    {
        ulong realDirtyBits = behaviour.syncVarDirtyBits;
        try
        {
            behaviour.syncVarDirtyBits = dirtyMask;

            using NetworkWriterPooled writer = NetworkWriterPool.Get();
            Compression.CompressVarUInt(writer, 1UL << behaviour.ComponentIndex);
            behaviour.Serialize(writer, false);

            receiver.Connection.Send(new EntityStateMessage { netId = identity.netId, payload = writer.ToArraySegment() });
        }
        finally
        {
            behaviour.syncVarDirtyBits = realDirtyBits;
        }
    }
#endif

    public static void SendFakeSyncVars(
        NetworkIdentity identity,
        NetworkBehaviour behaviour,
        Action applyFakeState,
        Action restoreRealState,
        IEnumerable<Wrappers.Player> receivers,
        uint dirtyMask = uint.MaxValue)
    {
        if (identity == null || behaviour == null || applyFakeState == null || restoreRealState == null || receivers == null)
            return;

#if SERVER_LE_8
        uint savedDirtyBits = GetSyncVarDirtyBits(behaviour);
        try
        {
            applyFakeState();
            foreach (Wrappers.Player receiver in receivers)
            {
                if (receiver?.Connection != null && !receiver.IsHost)
                {
                    SendUpdateVarsMessage(identity, behaviour, receiver, dirtyMask);
                }
            }
        }
        finally
        {
            restoreRealState();
            SetSyncVarDirtyBits(behaviour, savedDirtyBits);
        }
#else
        _ = dirtyMask;
        try
        {
            applyFakeState();
            foreach (Wrappers.Player receiver in receivers)
            {
                if (receiver?.Connection != null && !receiver.IsHost)
                {
                    SendSpawnMessage(identity, receiver);
                }
            }
        }
        finally
        {
            restoreRealState();
        }
#endif
    }
}
