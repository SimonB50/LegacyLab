#if SERVER_GE_6
using System;
using System.Reflection;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Player;

using UnityEngine;

#if SERVER_LE_8
using UnityEngine.Networking;
#else
using Mirror;
#endif

#if SERVER_GE_12
using PlayerRoles;
using PlayerRoles.FirstPersonControl;
using PlayerRoles.FirstPersonControl.Spawnpoints;
#endif

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Player;

#if SERVER_LE_11
// v6-v11: CharacterClassManager.ApplyProperties picks SpawnpointManager.GetRandomPosition and moves the player there
// (unless the change is "lite"). v5 is not patched: there the client chooses its own spawnpoint.

/// <summary>
/// Remembers the spawnpoint returned while <see cref="SpawningPatch"/> is inside ApplyProperties.
/// </summary>
[HarmonyPatch(typeof(SpawnpointManager), nameof(SpawnpointManager.GetRandomPosition))]
public static class SpawnpointCapturePatch
{
    public static void Postfix(GameObject __result)
    {
        if (SpawningPatch.Active)
            SpawningPatch.Spawnpoint = __result;
    }
}

[HarmonyPatch(typeof(CharacterClassManager), nameof(CharacterClassManager.ApplyProperties))]
public static class SpawningPatch
{
    [ThreadStatic]
    private static bool _active;

    [ThreadStatic]
    private static GameObject _spawnpoint;

    internal static bool Active
    {
        get => _active;
        set => _active = value;
    }

    internal static GameObject Spawnpoint
    {
        get => _spawnpoint;
        set => _spawnpoint = value;
    }

    public static void Prefix()
    {
        Active = true;
        Spawnpoint = null;
    }

#if SERVER_IS_6
    public static void Postfix(CharacterClassManager __instance)
    {
        const bool lite = false;
#else
    public static void Postfix(CharacterClassManager __instance, bool lite)
    {
#endif
        GameObject spawnpoint = Spawnpoint;
        Active = false;
        Spawnpoint = null;

        if (!NetworkServer.active || lite || __instance == null)
            return;

        PlayerWrapper player = PlayerWrapper.Get(__instance.gameObject);
        if (player == null || !player.IsAlive)
            return;

        Vector3 original = spawnpoint != null ? spawnpoint.transform.position : player.Position;
        var ev = new PlayerSpawningEventArgs(player, player.RoleType, original);
        PlayerEvents.OnPlayerSpawning(ev);

        if (ev.Position != original)
            player.Position = ev.Position;
    }

    public static void Finalizer()
    {
        Active = false;
        Spawnpoint = null;
    }
}
#elif SERVER_GE_14
// v14: PlayerRoleManager.InitializeNewRole calls RoleSpawnpointManager.SetPosition, which moves the player to the
// spawnpoint and raises the LabApi spawning events. It is replaced with the same logic plus our event.
[HarmonyPatch(typeof(RoleSpawnpointManager), nameof(RoleSpawnpointManager.SetPosition))]
public static class SpawningPatch
{
    public static bool Prefix(ReferenceHub hub, PlayerRoleBase newRole)
    {
        if (!NetworkServer.active || newRole is not IFpcRole fpcRole || fpcRole.SpawnpointHandler == null)
            return false;

        bool useSpawnPoint = fpcRole.SpawnpointHandler.TryGetSpawnpoint(out Vector3 position, out float horizontalRotation);
        bool spawnFlag = newRole.ServerSpawnFlags.HasFlag(RoleSpawnFlags.UseSpawnpoint);

        // Our event keeps its old meaning: raised only when the player is really moved to a spawnpoint.
        PlayerWrapper player = hub != null ? PlayerWrapper.Get(hub.gameObject) : null;
        if (player != null && useSpawnPoint && spawnFlag)
        {
            var ev = new PlayerSpawningEventArgs(player, Enums.RoleType.Of(newRole.RoleTypeId), position);
            PlayerEvents.OnPlayerSpawning(ev);
            position = ev.Position;
        }

        var labEv = new global::LabApi.Events.Arguments.PlayerEvents.PlayerSpawningEventArgs(hub, newRole, useSpawnPoint, position, horizontalRotation);
        global::LabApi.Events.Handlers.PlayerEvents.OnSpawning(labEv);
        if (!labEv.IsAllowed)
            return false;

        position = labEv.SpawnLocation;
        horizontalRotation = labEv.HorizontalRotation;
        useSpawnPoint = labEv.UseSpawnPoint;
        if (spawnFlag && useSpawnPoint)
        {
            hub.transform.position = position;
            if (fpcRole.FpcModule.MouseLook != null)
                fpcRole.FpcModule.MouseLook.CurrentHorizontal = horizontalRotation;
        }

        global::LabApi.Events.Handlers.PlayerEvents.OnSpawned(
            new global::LabApi.Events.Arguments.PlayerEvents.PlayerSpawnedEventArgs(hub, newRole, useSpawnPoint, position, horizontalRotation));
        return false;
    }
}
#else
// v12+: RoleSpawnpointManager subscribes a lambda to PlayerRoleManager.OnRoleChanged that moves the player to the
// spawnpoint. The lambda is replaced with the same logic plus the event.
[HarmonyPatch]
public static class SpawningPatch
{
    public static MethodBase TargetMethod()
    {
        Type closure = AccessTools.Inner(typeof(RoleSpawnpointManager), "<>c");
        return closure == null
            ? null
            : AccessTools.FirstMethod(closure, method => method.Name.StartsWith("<Init>", StringComparison.Ordinal) && method.GetParameters().Length == 3);
    }

    public static bool Prefix(ReferenceHub hub, PlayerRoleBase newRole)
    {
        if (!NetworkServer.active || newRole is not IFpcRole fpcRole || fpcRole.SpawnpointHandler == null)
            return false;

        if (!fpcRole.SpawnpointHandler.TryGetSpawnpoint(out Vector3 position, out float horizontalRotation))
            return false;

        if (!newRole.ServerSpawnFlags.HasFlag(RoleSpawnFlags.UseSpawnpoint))
            return false;

        PlayerWrapper player = hub != null ? PlayerWrapper.Get(hub.gameObject) : null;
        if (player != null)
        {
            var ev = new PlayerSpawningEventArgs(player, Enums.RoleType.Of(newRole.RoleTypeId), position);
            PlayerEvents.OnPlayerSpawning(ev);
            position = ev.Position;
        }

        hub.transform.position = position;
        fpcRole.FpcModule.MouseLook.CurrentHorizontal = horizontalRotation;
        return false;
    }
}
#endif
#endif
