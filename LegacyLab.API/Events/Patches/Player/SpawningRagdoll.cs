using HarmonyLib;

using LegacyLab.API.Enums;
using LegacyLab.API.Events.EventArgs.Player;

using UnityEngine;

#if SERVER_GE_11
using PlayerStatsSystem;
#endif

#if SERVER_GE_12
using PlayerRoles.Ragdolls;
#endif

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Player;

#if SERVER_LE_10
// v5-v10: PlayerStats.HurtPlayer calls RagdollManager.SpawnRagdoll when a player dies. Besides spawning the body, the
// method counts SCP kills for the round summary (v5-v9), which is replayed below when the body is blocked.
[HarmonyPatch(typeof(RagdollManager), nameof(RagdollManager.SpawnRagdoll))]
public static class SpawningRagdollPatch
{
#if SERVER_LE_7
    public static bool Prefix(RagdollManager __instance, Vector3 pos, int classID, PlayerStats.HitInfo ragdollInfo, string ownerID)
    {
        var ev = new PlayerSpawningRagdollEventArgs(PlayerWrapper.Get(ownerID), Enums.RoleType.Of(classID), pos, DamageType.FromHitInfo(ragdollInfo));
#elif SERVER_IS_8
    public static bool Prefix(RagdollManager __instance, Vector3 pos, int classId, PlayerStats.HitInfo ragdollInfo, int playerId)
    {
        var ev = new PlayerSpawningRagdollEventArgs(PlayerWrapper.Get(playerId), Enums.RoleType.Of(classId), pos, DamageType.FromHitInfo(ragdollInfo));
#else
    public static bool Prefix(RagdollManager __instance, Vector3 pos, int classId, PlayerStats.HitInfo ragdollInfo, int playerId)
    {
        var ev = new PlayerSpawningRagdollEventArgs(PlayerWrapper.Get(playerId), Enums.RoleType.Of((global::RoleType)classId), pos, DamageType.FromHitInfo(ragdollInfo));
#endif
        PlayerEvents.OnPlayerSpawningRagdoll(ev);
        if (ev.IsAllowed)
            return true;

        // Same statistics as the skipped game code.
#if SERVER_IS_5
        if (ragdollInfo.tool.Contains("SCP") || ragdollInfo.tool == "POCKET")
            __instance.CallCmdRegisterScpFrag();
#elif SERVER_IS_6
        if (ragdollInfo.tool.Contains("SCP") || ragdollInfo.tool == "POCKET")
            __instance.RegisterScpFrag();
#elif SERVER_GE_7 && SERVER_LE_9
        DamageTypes.DamageType damageType = ragdollInfo.GetDamageType();
        if (damageType.isScp || damageType == DamageTypes.Pocket)
            __instance.RegisterScpFrag();
#if SERVER_IS_9
        else if (damageType == DamageTypes.Grenade)
            RoundSummary.kills_by_frag++;
#endif
#endif
        return false;
    }
}
#elif SERVER_IS_11
// v11: PlayerStats.KillPlayer calls Ragdoll.ServerSpawnRagdoll; the body uses the dying player's role and position.
[HarmonyPatch(typeof(Ragdoll), nameof(Ragdoll.ServerSpawnRagdoll))]
public static class SpawningRagdollPatch
{
    public static bool Prefix(ReferenceHub hub, DamageHandlerBase handler) => SpawningRagdollEvents.Raise(hub, handler);
}
#else
// v12+: PlayerStats.KillPlayer calls RagdollManager.ServerSpawnRagdoll and ignores the returned ragdoll.
[HarmonyPatch(typeof(RagdollManager), nameof(RagdollManager.ServerSpawnRagdoll))]
public static class SpawningRagdollPatch
{
    public static bool Prefix(ReferenceHub owner, DamageHandlerBase handler, ref BasicRagdoll __result)
    {
        if (SpawningRagdollEvents.Raise(owner, handler))
            return true;

        __result = null;
        return false;
    }
}
#endif

#if SERVER_GE_11
internal static class SpawningRagdollEvents
{
    /// <returns>Whether the body may be spawned.</returns>
    internal static bool Raise(ReferenceHub hub, DamageHandlerBase handler)
    {
        if (hub == null)
            return true;

        PlayerWrapper player = PlayerWrapper.Get(hub);
        if (player == null)
            return true;

        var ev = new PlayerSpawningRagdollEventArgs(player, player.RoleType, hub.transform.position, DamageType.FromHandler(handler));
        PlayerEvents.OnPlayerSpawningRagdoll(ev);
        return ev.IsAllowed;
    }
}
#endif
