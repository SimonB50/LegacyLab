#if SERVER_GE_13
using CentralAuth;

using HarmonyLib;

using PlayerRoles.RoleAssign;

using Respawning;
#if SERVER_GE_14
using Respawning.Waves;
#endif

using DummyWrapper = LegacyLab.API.Features.Wrappers.Dummy;

namespace LegacyLab.API.Events.Patches.Player;

/// <summary>
/// Keeps the authentication manager from giving a dummy an offline user id (and from asking its missing client to
/// authenticate); <see cref="DummyWrapper.Spawn(string, Enums.RoleType)"/> sets the id itself.
/// </summary>
[HarmonyPatch(typeof(PlayerAuthenticationManager), nameof(PlayerAuthenticationManager.Start))]
public static class DummyAuthenticationPatch
{
    public static bool Prefix(PlayerAuthenticationManager __instance) => !DummyWrapper.IsDummy(__instance.gameObject);
}

/// <summary>
/// Leaves dummies out of the role assignment at round start (SCPs and humans) and late joins.
/// </summary>
[HarmonyPatch(typeof(RoleAssigner), nameof(RoleAssigner.CheckPlayer))]
public static class DummyRoleAssignPatch
{
    public static void Postfix(ReferenceHub hub, ref bool __result)
    {
        if (__result && hub != null && DummyWrapper.IsDummy(hub.gameObject))
            __result = false;
    }
}

/// <summary>
/// Leaves dummies out of respawn waves.
/// </summary>
#if SERVER_GE_14
[HarmonyPatch(typeof(WaveSpawner), nameof(WaveSpawner.CanBeSpawned))]
public static class DummyRespawnPatch
{
    public static void Postfix(ReferenceHub player, ref bool __result)
    {
        if (__result && player != null && DummyWrapper.IsDummy(player.gameObject))
            __result = false;
    }
}
#else
[HarmonyPatch(typeof(RespawnManager), nameof(RespawnManager.CheckSpawnable))]
public static class DummyRespawnPatch
{
    public static void Postfix(ReferenceHub ply, ref bool __result)
    {
        if (__result && ply != null && DummyWrapper.IsDummy(ply.gameObject))
            __result = false;
    }
}
#endif
#endif
