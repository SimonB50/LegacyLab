using System;
using System.Collections.Generic;
using System.Reflection;

using HarmonyLib;

using UnityEngine;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
using UnityEngine.Networking;
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using Mirror;
#endif

namespace MistakenLab.API.Features;

public static class NetworkHelper
{
    private static readonly MethodInfo SendSpawnMessageMethod =
        AccessTools.Method(typeof(NetworkServer), "SendSpawnMessage");

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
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

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        NetworkWriter writer = new();
        writer.StartMessage(1);
        writer.Write(identity.netId);
        writer.FinishMessage();
        receiver.Connection.SendWriter(writer, 0);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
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
        if (identity == null || receiver?.Connection == null || SendSpawnMessageMethod == null)
            return;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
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
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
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
        if (identity == null || receiver?.Connection == null)
            return;

        if (receiver.NetworkIdentity == null || receiver.NetworkIdentity.netId != identity.netId)
        {
            SendDestroyMessage(identity, receiver);
        }

        SendSpawnMessage(identity, receiver);
    }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
    public static void SendUpdateVarsMessage(
        NetworkIdentity identity,
        NetworkBehaviour dirtyBehaviour,
        Wrappers.Player receiver,
        uint dirtyMask = uint.MaxValue)
    {
        if (identity == null || dirtyBehaviour == null || receiver?.Connection == null)
            return;

        dirtyBehaviour.SetDirtyBit(dirtyMask);

        NetworkWriter writer = new();
        writer.StartMessage(8);
        writer.Write(identity.netId);
        NetworkBehaviour[] behaviours = identity.GetComponents<NetworkBehaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] == dirtyBehaviour)
            {
                dirtyBehaviour.OnSerialize(writer, false);
            }
            else
            {
                writer.WritePackedUInt32(0U);
            }
        }

        writer.FinishMessage();
        receiver.Connection.SendWriter(writer, 0);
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
        if (identity == null || behaviour == null || applyFakeState == null || restoreRealState == null || receiver?.Connection == null)
            return;

        try
        {
            behaviour.ClearAllDirtyBits();
            applyFakeState();
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
            SendUpdateVarsMessage(identity, behaviour, receiver, dirtyMask);
#else
            _ = dirtyMask;
            SendSpawnMessage(identity, receiver);
#endif
        }
        finally
        {
            restoreRealState();
            behaviour.ClearAllDirtyBits();
        }
    }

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

        try
        {
            behaviour.ClearAllDirtyBits();
            applyFakeState();
            foreach (Wrappers.Player receiver in receivers)
            {
                if (receiver?.Connection != null)
                {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
                    SendUpdateVarsMessage(identity, behaviour, receiver, dirtyMask);
#else
                    _ = dirtyMask;
                    SendSpawnMessage(identity, receiver);
#endif
                }
            }
        }
        finally
        {
            restoreRealState();
            behaviour.ClearAllDirtyBits();
        }
    }
}
