using System;

using HarmonyLib;

using MistakenLab.API.Events.EventArgs.Player;

using UnityEngine;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
using UnityEngine.Networking;
#else
using Mirror;
#endif

#if SERVER_IS_12 || SERVER_IS_13
using PlayerRoles;
#endif

using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;
using RoleTypeEnum = MistakenLab.API.Enums.RoleType;

namespace MistakenLab.API.Events.Patches.Player;

public static class RoleChangeGuard
{
    [ThreadStatic]
    private static bool _inRoleChange;

    [ThreadStatic]
    private static bool _inEscape;

    [ThreadStatic]
    private static RoleTypeEnum _pendingEscapeRole;

    public static bool InRoleChange
    {
        get => _inRoleChange;
        set => _inRoleChange = value;
    }

    public static bool InEscape
    {
        get => _inEscape;
        set => _inEscape = value;
    }

    public static RoleTypeEnum PendingEscapeRole
    {
        get => _pendingEscapeRole;
        set => _pendingEscapeRole = value;
    }
}

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
[HarmonyPatch(typeof(CharacterClassManager), nameof(CharacterClassManager.SetPlayersClass))]
public static class SetPlayersClassPatch
{
    public struct RoleState
    {
        public bool IsOuterCall;
        public PlayerWrapper Player;
        public RoleTypeEnum OldRole;
        public bool IsLite;
        public bool IsEscaped;
    }

    [HarmonyPrefix]
    public static bool Prefix(
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        [HarmonyArgument(0)] ref int classid,
#else
        [HarmonyArgument(0)] ref global::RoleType classid,
#endif
        [HarmonyArgument(1)] GameObject ply,
#if SERVER_IS_7 || SERVER_IS_8
        [HarmonyArgument(2)] bool lite,
#elif SERVER_IS_9 || SERVER_IS_10
        [HarmonyArgument(2)] bool lite,
        [HarmonyArgument(3)] bool escape,
#elif SERVER_IS_11
        [HarmonyArgument(2)] CharacterClassManager.SpawnReason spawnReason,
        [HarmonyArgument(3)] bool lite,
#endif
        out RoleState __state)
    {
        __state = default;

        if (!NetworkServer.active || ply == null || RoleChangeGuard.InRoleChange)
        {
            return true;
        }

        PlayerWrapper player = PlayerWrapper.Get(ply);
        if (player == null)
        {
            return true;
        }

        RoleTypeEnum oldRole = player.RoleType;
        RoleTypeEnum newRole = new(classid);

#if SERVER_IS_5 || SERVER_IS_6
        bool isLite = false;
        bool isEscaped = RoleChangeGuard.InEscape;
#elif SERVER_IS_7 || SERVER_IS_8
        bool isLite = lite;
        bool isEscaped = RoleChangeGuard.InEscape;
#elif SERVER_IS_9 || SERVER_IS_10
        bool isLite = lite;
        bool isEscaped = escape || RoleChangeGuard.InEscape;
#elif SERVER_IS_11
        bool isLite = lite;
        bool isEscaped = spawnReason == CharacterClassManager.SpawnReason.Escaped || RoleChangeGuard.InEscape;
#endif

        var ev = new PlayerChangingRoleEventArgs(player, oldRole, newRole, isLite, isEscaped);
        PlayerEvents.OnPlayerChangingRole(ev);

        if (!ev.IsAllowed || ev.NewRole == null)
        {
            return false;
        }

        classid = ev.NewRole.Value;
        RoleChangeGuard.InRoleChange = true;
        __state = new RoleState
        {
            IsOuterCall = true,
            Player = player,
            OldRole = oldRole,
            IsLite = isLite,
            IsEscaped = isEscaped,
        };

        return true;
    }

    [HarmonyPostfix]
    public static void Postfix(RoleState __state)
    {
        if (!__state.IsOuterCall)
        {
            return;
        }

        RoleChangeGuard.InRoleChange = false;
        if (__state.Player != null)
        {
            PlayerEvents.OnPlayerChangedRole(new PlayerChangedRoleEventArgs(
                __state.Player,
                __state.OldRole,
                __state.Player.RoleType,
                __state.IsLite,
                __state.IsEscaped));
        }
    }
}

#if SERVER_IS_5 || SERVER_IS_6
[HarmonyPatch(typeof(CharacterClassManager), nameof(CharacterClassManager.SetClassID))]
#else
[HarmonyPatch(typeof(CharacterClassManager), nameof(CharacterClassManager.SetClassIDAdv))]
#endif
public static class SetClassIdPatch
{
    [HarmonyPrefix]
    public static bool Prefix(
        CharacterClassManager __instance,
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        [HarmonyArgument(0)] ref int id,
#else
        [HarmonyArgument(0)] ref global::RoleType id,
#endif
#if SERVER_IS_7 || SERVER_IS_8
        [HarmonyArgument(1)] bool lite,
#elif SERVER_IS_9 || SERVER_IS_10
        [HarmonyArgument(1)] bool lite,
        [HarmonyArgument(2)] bool escape,
#elif SERVER_IS_11
        [HarmonyArgument(1)] bool lite,
        [HarmonyArgument(2)] CharacterClassManager.SpawnReason spawnReason,
#endif
        out SetPlayersClassPatch.RoleState __state)
    {
        __state = default;

        if (!NetworkServer.active || __instance == null || RoleChangeGuard.InRoleChange)
        {
            return true;
        }

        PlayerWrapper player = PlayerWrapper.Get(__instance.gameObject);
        if (player == null)
        {
            return true;
        }

        RoleTypeEnum oldRole = player.RoleType;
        RoleTypeEnum newRole = new(id);

#if SERVER_IS_5 || SERVER_IS_6
        bool isLite = false;
        bool isEscaped = RoleChangeGuard.InEscape;
#elif SERVER_IS_7 || SERVER_IS_8
        bool isLite = lite;
        bool isEscaped = RoleChangeGuard.InEscape;
#elif SERVER_IS_9 || SERVER_IS_10
        bool isLite = lite;
        bool isEscaped = escape || RoleChangeGuard.InEscape;
#elif SERVER_IS_11
        bool isLite = lite;
        bool isEscaped = spawnReason == CharacterClassManager.SpawnReason.Escaped || RoleChangeGuard.InEscape;
#endif

        var ev = new PlayerChangingRoleEventArgs(player, oldRole, newRole, isLite, isEscaped);
        PlayerEvents.OnPlayerChangingRole(ev);

        if (!ev.IsAllowed || ev.NewRole == null)
        {
            return false;
        }

        id = ev.NewRole.Value;
        RoleChangeGuard.InRoleChange = true;
        __state = new SetPlayersClassPatch.RoleState
        {
            IsOuterCall = true,
            Player = player,
            OldRole = oldRole,
            IsLite = isLite,
            IsEscaped = isEscaped,
        };

        return true;
    }

    [HarmonyPostfix]
    public static void Postfix(SetPlayersClassPatch.RoleState __state)
    {
        if (!__state.IsOuterCall)
        {
            return;
        }

        RoleChangeGuard.InRoleChange = false;
        if (__state.Player != null)
        {
            PlayerEvents.OnPlayerChangedRole(new PlayerChangedRoleEventArgs(
                __state.Player,
                __state.OldRole,
                __state.Player.RoleType,
                __state.IsLite,
                __state.IsEscaped));
        }
    }
}
#elif SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch(typeof(PlayerRoleManager), nameof(PlayerRoleManager.ServerSetRole))]
public static class ServerSetRolePatch
{
    public struct RoleState
    {
        public bool Executed;
        public PlayerWrapper Player;
        public RoleTypeEnum OldRole;
        public bool IsLite;
        public bool IsEscaped;
    }

    [HarmonyPrefix]
    public static bool Prefix(
        PlayerRoleManager __instance,
        [HarmonyArgument(0)] ref RoleTypeId newRole,
        [HarmonyArgument(1)] RoleChangeReason reason,
        [HarmonyArgument(2)] RoleSpawnFlags spawnFlags,
        out RoleState __state)
    {
        __state = default;

        if (!NetworkServer.active || __instance == null || __instance.Hub == null)
        {
            return true;
        }

        if (RoleChangeGuard.PendingEscapeRole != null)
        {
            newRole = RoleChangeGuard.PendingEscapeRole.Value;
            RoleChangeGuard.PendingEscapeRole = null;
        }

        PlayerWrapper player = PlayerWrapper.Get(__instance.Hub);
        if (player == null)
        {
            return true;
        }

        RoleTypeEnum oldRole = player.RoleType;
        RoleTypeEnum targetRole = new(newRole);
        bool isLite = spawnFlags == RoleSpawnFlags.None;
        bool isEscaped = reason == RoleChangeReason.Escaped || RoleChangeGuard.InEscape;

        var ev = new PlayerChangingRoleEventArgs(player, oldRole, targetRole, isLite, isEscaped);
        PlayerEvents.OnPlayerChangingRole(ev);

        if (!ev.IsAllowed || ev.NewRole == null)
        {
            return false;
        }

        newRole = ev.NewRole.Value;
        __state = new RoleState
        {
            Executed = true,
            Player = player,
            OldRole = oldRole,
            IsLite = isLite,
            IsEscaped = isEscaped,
        };

        return true;
    }

    [HarmonyPostfix]
    public static void Postfix(RoleState __state)
    {
        if (!__state.Executed || __state.Player == null)
        {
            return;
        }

        PlayerEvents.OnPlayerChangedRole(new PlayerChangedRoleEventArgs(
            __state.Player,
            __state.OldRole,
            __state.Player.RoleType,
            __state.IsLite,
            __state.IsEscaped));
    }
}
#endif
