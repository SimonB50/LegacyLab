using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Round;

#if SERVER_GE_10
using Respawning;
#endif

namespace LegacyLab.API.Events.Patches.Round;

#if SERVER_LE_9
[HarmonyPatch(typeof(MTFRespawn), "RespawnDeadPlayers")]
public static class RespawningTeamPatch
{
    [HarmonyPrefix]
    public static bool Prefix(MTFRespawn __instance)
    {
        if (__instance == null)
            return true;

        Enums.Team team = __instance.nextWaveIsCI ? Enums.Team.ChaosInsurgency : Enums.Team.FoundationForces;
        var ev = new RespawningTeamEventArgs(team, true);
        RoundEvents.OnRespawningTeam(ev);

        if (!ev.IsAllowed)
            return false;

        if (ev.Team == Enums.Team.ChaosInsurgency)
            __instance.nextWaveIsCI = true;
        else if (ev.Team == Enums.Team.FoundationForces)
            __instance.nextWaveIsCI = false;

        return true;
    }
}
#elif SERVER_GE_10
[HarmonyPatch(typeof(RespawnManager), nameof(RespawnManager.Spawn))]
public static class RespawningTeamPatch
{
    [HarmonyPrefix]
    public static bool Prefix(RespawnManager __instance)
    {
        if (__instance == null || __instance.NextKnownTeam == SpawnableTeamType.None)
            return true;

        Enums.Team team = __instance.NextKnownTeam == SpawnableTeamType.ChaosInsurgency
            ? Enums.Team.ChaosInsurgency
            : Enums.Team.FoundationForces;

        var ev = new RespawningTeamEventArgs(team, true);
        RoundEvents.OnRespawningTeam(ev);

        if (!ev.IsAllowed)
        {
            __instance.NextKnownTeam = SpawnableTeamType.None;
            return false;
        }

        if (ev.Team == Enums.Team.ChaosInsurgency)
            __instance.NextKnownTeam = SpawnableTeamType.ChaosInsurgency;
        else if (ev.Team == Enums.Team.FoundationForces)
            __instance.NextKnownTeam = SpawnableTeamType.NineTailedFox;

        return true;
    }
}
#endif
