using System.Collections.Generic;
using System.Reflection;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Player;

#if SERVER_GE_12
using PlayerRoles.FirstPersonControl;
using RelativePositioning;
#endif

using UnityEngine;

namespace LegacyLab.API.Events.Patches.Player;

public static class SyncingPositionState
{
    internal static readonly SyncingPositionEventArgs ReusableArgs =
        new(null, Vector3.zero, Vector3.zero, 0f, 0f, 0f, 0f, 0.02f);

    private static readonly Dictionary<int, float> LastSyncTimeByPlayerId = new();

    /// <summary>
    /// Forgets the per-player timestamps (player ids only grow, so the map would otherwise never shrink).
    /// </summary>
    internal static void Clear() => LastSyncTimeByPlayerId.Clear();

    internal static float GetDeltaTime(int playerId)
    {
        float now = Time.unscaledTime;
        if (playerId <= 0)
            return 0.02f;

        if (LastSyncTimeByPlayerId.TryGetValue(playerId, out float prev))
        {
            LastSyncTimeByPlayerId[playerId] = now;
            float dt = now - prev;
            return dt > 0.0001f && dt < 5f ? dt : 0.02f;
        }

        LastSyncTimeByPlayerId[playerId] = now;
        return 0.02f;
    }
}

#if SERVER_LE_8
[HarmonyPatch(typeof(PlyMovementSync), "CmdSyncData")]
public static class SyncingPositionPatch
{
    public static bool Prefix(PlyMovementSync __instance, ref float rot, ref Vector3 pos, ref float x)
    {
        if (__instance == null || !PlayerEvents.HasSyncingPositionSubscribers)
            return true;

        Features.Wrappers.Player player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        float dt = SyncingPositionState.GetDeltaTime(player.Id);
        SyncingPositionState.ReusableArgs.Reset(
            player,
            __instance.position,
            pos,
            __instance.rotX,
            __instance.rotation,
            x,
            rot,
            dt);

        PlayerEvents.OnSyncingPosition(SyncingPositionState.ReusableArgs);
        if (!SyncingPositionState.ReusableArgs.IsAllowed)
        {
#if SERVER_IS_5
            __instance.CallRpcMoveBack(__instance.position);
#else
            if (__instance.connectionToClient != null)
                __instance.CallTargetSetPosition(__instance.connectionToClient, __instance.position);
#endif
            return false;
        }

        pos = SyncingPositionState.ReusableArgs.NewPosition;
        rot = SyncingPositionState.ReusableArgs.Yaw;
        x = SyncingPositionState.ReusableArgs.Pitch;
        return true;
    }
}
#elif SERVER_IS_9
[HarmonyPatch(typeof(PlyMovementSync), nameof(PlyMovementSync.CallCmdSendPosition))]
public static class SyncingPositionPatch
{
    public static bool Prefix(PlyMovementSync __instance, ref Vector3 pos)
    {
        if (__instance == null || !PlayerEvents.HasSyncingPositionSubscribers)
            return true;

        Features.Wrappers.Player player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        float dt = SyncingPositionState.GetDeltaTime(player.Id);
        Vector2 curRot = __instance.Rotations;
        SyncingPositionState.ReusableArgs.Reset(
            player,
            __instance.RealModelPosition,
            pos,
            curRot.x,
            curRot.y,
            curRot.x,
            curRot.y,
            dt);

        PlayerEvents.OnSyncingPosition(SyncingPositionState.ReusableArgs);
        if (!SyncingPositionState.ReusableArgs.IsAllowed)
        {
            __instance.OverridePosition(__instance.RealModelPosition, curRot.y, false);
            return false;
        }

        pos = SyncingPositionState.ReusableArgs.NewPosition;
        return true;
    }
}

[HarmonyPatch(typeof(PlyMovementSync), nameof(PlyMovementSync.CallCmdSendRotations))]
public static class SyncingRotationPatch
{
    public static bool Prefix(PlyMovementSync __instance, ref Vector2 rot)
    {
        if (__instance == null || !PlayerEvents.HasSyncingPositionSubscribers)
            return true;

        Features.Wrappers.Player player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        float dt = SyncingPositionState.GetDeltaTime(player.Id);
        Vector2 curRot = __instance.Rotations;
        Vector3 curPos = __instance.RealModelPosition;
        SyncingPositionState.ReusableArgs.Reset(
            player,
            curPos,
            curPos,
            curRot.x,
            curRot.y,
            rot.x,
            rot.y,
            dt);

        PlayerEvents.OnSyncingPosition(SyncingPositionState.ReusableArgs);
        if (!SyncingPositionState.ReusableArgs.IsAllowed)
            return false;

        rot = new Vector2(SyncingPositionState.ReusableArgs.Pitch, SyncingPositionState.ReusableArgs.Yaw);
        return true;
    }
}
#elif SERVER_IS_10
[HarmonyPatch(typeof(PlayerMovementSync), "ReceivePosition", typeof(Vector3))]
public static class SyncingPositionPatch
{
    public static bool Prefix(PlayerMovementSync __instance, ref Vector3 position)
    {
        if (__instance == null || !PlayerEvents.HasSyncingPositionSubscribers)
            return true;

        Features.Wrappers.Player player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        float dt = SyncingPositionState.GetDeltaTime(player.Id);
        Vector2 curRot = __instance.Rotations;
        Vector3 oldPos = __instance.GetRealPosition();
        SyncingPositionState.ReusableArgs.Reset(
            player,
            oldPos,
            position,
            curRot.x,
            curRot.y,
            curRot.x,
            curRot.y,
            dt);

        PlayerEvents.OnSyncingPosition(SyncingPositionState.ReusableArgs);
        if (!SyncingPositionState.ReusableArgs.IsAllowed)
        {
            __instance.OverridePosition(oldPos, curRot.y, false);
            return false;
        }

        position = SyncingPositionState.ReusableArgs.NewPosition;
        return true;
    }
}

[HarmonyPatch(typeof(PlayerMovementSync), "ReceiveRotation", typeof(Vector2))]
public static class SyncingRotationPatch
{
    public static bool Prefix(PlayerMovementSync __instance, ref Vector2 rotation)
    {
        if (__instance == null || !PlayerEvents.HasSyncingPositionSubscribers)
            return true;

        Features.Wrappers.Player player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        float dt = SyncingPositionState.GetDeltaTime(player.Id);
        Vector2 curRot = __instance.Rotations;
        Vector3 curPos = __instance.GetRealPosition();
        SyncingPositionState.ReusableArgs.Reset(
            player,
            curPos,
            curPos,
            curRot.x,
            curRot.y,
            rotation.x,
            rotation.y,
            dt);

        PlayerEvents.OnSyncingPosition(SyncingPositionState.ReusableArgs);
        if (!SyncingPositionState.ReusableArgs.IsAllowed)
            return false;

        rotation = new Vector2(SyncingPositionState.ReusableArgs.Pitch, SyncingPositionState.ReusableArgs.Yaw);
        return true;
    }
}
#elif SERVER_IS_11
[HarmonyPatch(typeof(PlayerMovementSync), "ReceivePosition", typeof(Vector3), typeof(bool))]
public static class SyncingPositionPatch
{
    public static bool Prefix(PlayerMovementSync __instance, ref Vector3 position)
    {
        if (__instance == null || !PlayerEvents.HasSyncingPositionSubscribers)
            return true;

        Features.Wrappers.Player player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        float dt = SyncingPositionState.GetDeltaTime(player.Id);
        Vector2 curRot = __instance.Rotations;
        Vector3 oldPos = __instance.GetRealPosition();
        SyncingPositionState.ReusableArgs.Reset(
            player,
            oldPos,
            position,
            curRot.x,
            curRot.y,
            curRot.x,
            curRot.y,
            dt);

        PlayerEvents.OnSyncingPosition(SyncingPositionState.ReusableArgs);
        if (!SyncingPositionState.ReusableArgs.IsAllowed)
        {
            __instance.OverridePosition(oldPos, null, false);
            return false;
        }

        position = SyncingPositionState.ReusableArgs.NewPosition;
        return true;
    }
}

[HarmonyPatch(typeof(PlayerMovementSync), "ReceiveRotation", typeof(Vector2))]
public static class SyncingRotationPatch
{
    public static bool Prefix(PlayerMovementSync __instance, ref Vector2 rotation)
    {
        if (__instance == null || !PlayerEvents.HasSyncingPositionSubscribers)
            return true;

        Features.Wrappers.Player player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        float dt = SyncingPositionState.GetDeltaTime(player.Id);
        Vector2 curRot = __instance.Rotations;
        Vector3 curPos = __instance.GetRealPosition();
        SyncingPositionState.ReusableArgs.Reset(
            player,
            curPos,
            curPos,
            curRot.x,
            curRot.y,
            rotation.x,
            rotation.y,
            dt);

        PlayerEvents.OnSyncingPosition(SyncingPositionState.ReusableArgs);
        if (!SyncingPositionState.ReusableArgs.IsAllowed)
            return false;

        rotation = new Vector2(SyncingPositionState.ReusableArgs.Pitch, SyncingPositionState.ReusableArgs.Yaw);
        return true;
    }
}
#elif SERVER_GE_12
[HarmonyPatch(typeof(FpcMouseLook), nameof(FpcMouseLook.ApplySyncValues))]
public static class SyncingPositionPatch
{
    public static bool Prefix(FpcMouseLook __instance, ushort horizontal, ushort vertical)
    {
        if (__instance == null || !PlayerEvents.HasSyncingPositionSubscribers)
            return true;

        // Runs for every movement packet of every player: read the (publicized) fields directly, no reflection.
        ReferenceHub hub = __instance._hub;
        FirstPersonMovementModule fpmm = __instance._fpmm;
        if (hub == null || fpmm == null)
            return true;

        Features.Wrappers.Player player = Features.Wrappers.Player.Get(hub);
        if (player == null)
            return true;

        float dt = SyncingPositionState.GetDeltaTime(player.Id);
        Vector3 oldPos = hub.transform.position;
        RelativePosition recvRelPos = fpmm.Motor.ReceivedPosition;
        Vector3 newPos = recvRelPos.Position;

        float rawYaw = Mathf.Lerp(0f, 360f, horizontal / 65535f);
        float newYaw = WaypointBase.GetWorldRotation(recvRelPos.WaypointId, Quaternion.Euler(Vector3.up * rawYaw)).eulerAngles.y;
        float newPitch = Mathf.Lerp(-88f, 88f, vertical / 65535f);

        SyncingPositionState.ReusableArgs.Reset(
            player,
            oldPos,
            newPos,
            __instance.CurrentVertical,
            __instance.CurrentHorizontal,
            newPitch,
            newYaw,
            dt);

        PlayerEvents.OnSyncingPosition(SyncingPositionState.ReusableArgs);
        if (!SyncingPositionState.ReusableArgs.IsAllowed)
        {
#if SERVER_GE_14
            FpcExtensionMethods.TryOverridePosition(hub, oldPos);
#else
            FpcExtensionMethods.TryOverridePosition(hub, oldPos, Vector3.zero);
#endif
            return false;
        }

        if (SyncingPositionState.ReusableArgs.NewPosition != newPos)
        {
            fpmm.Motor.ReceivedPosition = new RelativePosition(SyncingPositionState.ReusableArgs.NewPosition);
        }

        return true;
    }
}
#endif
