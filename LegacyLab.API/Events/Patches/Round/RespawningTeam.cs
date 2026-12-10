using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Round;

#if SERVER_GE_10
using Respawning;
#endif

#if SERVER_GE_14
using PlayerRoles;

using Respawning.Waves;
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
#elif SERVER_GE_14
/// <summary>
/// Raises <c>RespawningTeam</c> right before a wave spawns (after its entry animation). Changing the team swaps in
/// the other faction's wave of the same kind (main or mini); cancelling drops the wave and restarts its timer.
/// </summary>
[HarmonyPatch(typeof(WaveManager), nameof(WaveManager.Spawn))]
public static class RespawningTeamPatch
{
    [HarmonyPrefix]
    public static bool Prefix(ref SpawnableWaveBase wave)
    {
        if (wave == null)
            return true;

        Enums.Team team = wave.TargetFaction switch
        {
            Faction.FoundationEnemy => Enums.Team.ChaosInsurgency,
            Faction.FoundationStaff => Enums.Team.FoundationForces,
            _ => null,
        };

        if (team == null)
            return true;

        var ev = new RespawningTeamEventArgs(team, true);
        RoundEvents.OnRespawningTeam(ev);

        if (!ev.IsAllowed)
        {
            WaveManager._nextWave = null;
            WaveManager.State = WaveQueueState.Idle;
            if (wave is TimeBasedWave timed)
                timed.Timer.Reset();

            return false;
        }

        if (ev.Team == team)
            return true;

        Faction faction;
        if (ev.Team == Enums.Team.ChaosInsurgency)
            faction = Faction.FoundationEnemy;
        else if (ev.Team == Enums.Team.FoundationForces)
            faction = Faction.FoundationStaff;
        else
            return true;

        bool miniWave = wave is IMiniWave;
        foreach (SpawnableWaveBase candidate in WaveManager.Waves)
        {
            if (candidate.TargetFaction == faction && candidate is IMiniWave == miniWave)
            {
                wave = candidate;
                break;
            }
        }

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
