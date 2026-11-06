#if SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using Respawning;
#endif
using UnityEngine;

namespace MistakenLab.API.Features.Wrappers;

public static class Respawn
{
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
    private static MTFRespawn Controller =>
        PlayerManager.localPlayer != null ? PlayerManager.localPlayer.GetComponent<MTFRespawn>() : null;
#endif

    public static float TimeUntilRespawn
    {
        get
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            MTFRespawn ctrl = Controller;
            return ctrl != null ? Mathf.Max(0f, ctrl.timeToNextRespawn) : 0f;
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (RespawnManager.Singleton == null)
                return 0f;

            return Mathf.Max(
                0f,
                RespawnManager.Singleton._timeForNextSequence - (float)RespawnManager.Singleton._stopwatch.Elapsed.TotalSeconds);
#endif
        }

        set
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            MTFRespawn ctrl = Controller;
            if (ctrl != null)
                ctrl.timeToNextRespawn = Mathf.Max(0f, value);
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (RespawnManager.Singleton != null)
            {
                RespawnManager.Singleton._timeForNextSequence = Mathf.Max(0f, value);
                RespawnManager.Singleton._stopwatch.Restart();
            }
#endif
        }
    }

    public static Enums.Team NextKnownTeam
    {
        get
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            MTFRespawn ctrl = Controller;
            if (ctrl == null)
                return Enums.Team.None;
            return ctrl.nextWaveIsCI ? Enums.Team.ChaosInsurgency : Enums.Team.FoundationForces;
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (RespawnManager.Singleton == null)
                return Enums.Team.None;

            return RespawnManager.Singleton.NextKnownTeam switch
            {
                SpawnableTeamType.NineTailedFox => Enums.Team.FoundationForces,
                SpawnableTeamType.ChaosInsurgency => Enums.Team.ChaosInsurgency,
                _ => Enums.Team.None,
            };
#endif
        }

        set
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            MTFRespawn ctrl = Controller;
            if (ctrl == null || value == null)
                return;

            if (value == Enums.Team.ChaosInsurgency)
                ctrl.nextWaveIsCI = true;
            else if (value == Enums.Team.FoundationForces)
                ctrl.nextWaveIsCI = false;
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (RespawnManager.Singleton == null || value == null)
                return;

            if (value == Enums.Team.ChaosInsurgency)
                RespawnManager.Singleton.NextKnownTeam = SpawnableTeamType.ChaosInsurgency;
            else if (value == Enums.Team.FoundationForces)
                RespawnManager.Singleton.NextKnownTeam = SpawnableTeamType.NineTailedFox;
            else if (value == Enums.Team.None)
                RespawnManager.Singleton.NextKnownTeam = SpawnableTeamType.None;
#endif
        }
    }

    public static bool IsSpawning
    {
        get
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            MTFRespawn ctrl = Controller;
            return ctrl != null && (ctrl.loaded || ctrl.chopperStarted);
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (RespawnManager.Singleton == null)
                return false;

            RespawnManager.RespawnSequencePhase seq = RespawnManager.CurrentSequence();
            return seq == RespawnManager.RespawnSequencePhase.PlayingEntryAnimations
                || seq == RespawnManager.RespawnSequencePhase.SpawningSelectedTeam;
#endif
        }
    }

    public static void SpawnMtf()
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        MTFRespawn ctrl = Controller;
        if (ctrl == null)
            return;

        ctrl.nextWaveIsCI = false;
        ctrl.RespawnDeadPlayers();
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        RespawnManager.Singleton?.ForceSpawnTeam(SpawnableTeamType.NineTailedFox);
#endif
    }

    public static void SpawnChaos()
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        MTFRespawn ctrl = Controller;
        if (ctrl == null)
            return;

        ctrl.nextWaveIsCI = true;
        ctrl.RespawnDeadPlayers();
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        RespawnManager.Singleton?.ForceSpawnTeam(SpawnableTeamType.ChaosInsurgency);
#endif
    }

    public static void Spawn(Enums.Team team)
    {
        if (team == Enums.Team.ChaosInsurgency)
            SpawnChaos();
        else if (team == Enums.Team.FoundationForces)
            SpawnMtf();
    }
}
