#if SERVER_GE_10
using Respawning;
#endif

#if SERVER_GE_12
using System.Linq;
#endif

#if SERVER_GE_14
using PlayerRoles;

using Respawning.Waves;
using Respawning.Waves.Generic;
#endif

using LegacyLab.API.Enums;

using UnityEngine;

namespace LegacyLab.API.Features.Wrappers;

public static class Respawn
{
#if SERVER_LE_9
    private static MTFRespawn Controller =>
        PlayerManager.localPlayer != null ? PlayerManager.localPlayer.GetComponent<MTFRespawn>() : null;
#endif

    public static float TimeUntilRespawn
    {
        get
        {
#if SERVER_LE_9
            MTFRespawn ctrl = Controller;
            return ctrl != null ? Mathf.Max(0f, ctrl.timeToNextRespawn) : 0f;
#elif SERVER_GE_14
            float? soonest = null;
            foreach (SpawnableWaveBase wave in WaveManager.Waves)
            {
                if (wave is TimeBasedWave timed && wave is not IMiniWave && wave.Configuration.IsEnabled)
                    soonest = soonest.HasValue ? Mathf.Min(soonest.Value, timed.Timer.TimeLeft) : timed.Timer.TimeLeft;
            }

            return Mathf.Max(0f, soonest ?? 0f);
#elif SERVER_GE_10
            if (RespawnManager.Singleton == null)
                return 0f;

            return Mathf.Max(
                0f,
                RespawnManager.Singleton._timeForNextSequence - (float)RespawnManager.Singleton._stopwatch.Elapsed.TotalSeconds);
#endif
        }

        set
        {
#if SERVER_LE_9
            MTFRespawn ctrl = Controller;
            if (ctrl != null)
                ctrl.timeToNextRespawn = Mathf.Max(0f, value);
#elif SERVER_GE_14
            foreach (SpawnableWaveBase wave in WaveManager.Waves)
            {
                if (wave is TimeBasedWave timed && wave is not IMiniWave)
                    timed.Timer.SetTime(timed.Timer.SpawnIntervalSeconds - Mathf.Max(0f, value));
            }
#elif SERVER_GE_10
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
#if SERVER_LE_9
            MTFRespawn ctrl = Controller;
            if (ctrl == null)
                return Enums.Team.None;
            return ctrl.nextWaveIsCI ? Enums.Team.ChaosInsurgency : Enums.Team.FoundationForces;
#elif SERVER_GE_14
            return WaveManager.State != WaveQueueState.Idle && WaveManager._nextWave != null
                ? FromFaction(WaveManager._nextWave.TargetFaction)
                : Enums.Team.None;
#elif SERVER_GE_10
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
#if SERVER_LE_9
            MTFRespawn ctrl = Controller;
            if (ctrl == null || value == null)
                return;

            if (value == Enums.Team.ChaosInsurgency)
                ctrl.nextWaveIsCI = true;
            else if (value == Enums.Team.FoundationForces)
                ctrl.nextWaveIsCI = false;
#elif SERVER_GE_14
            // v14 picks a wave only when its timer runs out; this changes (or with None cancels) a wave already picked.
            if (value == null || WaveManager.State == WaveQueueState.Idle || WaveManager._nextWave == null)
                return;

            if (value == Enums.Team.None)
            {
                WaveManager._nextWave = null;
                WaveManager.State = WaveQueueState.Idle;
            }
            else if (TryGetWave(value, WaveManager._nextWave is IMiniWave, out SpawnableWaveBase wave))
            {
                WaveManager._nextWave = wave;
            }
#elif SERVER_GE_10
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
#if SERVER_LE_9
            MTFRespawn ctrl = Controller;
            return ctrl != null && (ctrl.loaded || ctrl.chopperStarted);
#elif SERVER_GE_14
            return WaveManager.State != WaveQueueState.Idle;
#elif SERVER_GE_10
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
#if SERVER_LE_9
        MTFRespawn ctrl = Controller;
        if (ctrl == null)
            return;

        ctrl.nextWaveIsCI = false;
        ctrl.RespawnDeadPlayers();
#elif SERVER_GE_14
        if (TryGetWave(Enums.Team.FoundationForces, false, out SpawnableWaveBase wave))
            WaveManager.InitiateRespawn(wave);
#elif SERVER_GE_10
        RespawnManager.Singleton?.ForceSpawnTeam(SpawnableTeamType.NineTailedFox);
#endif
    }

    public static void SpawnChaos()
    {
#if SERVER_LE_9
        MTFRespawn ctrl = Controller;
        if (ctrl == null)
            return;

        ctrl.nextWaveIsCI = true;
        ctrl.RespawnDeadPlayers();
#elif SERVER_GE_14
        if (TryGetWave(Enums.Team.ChaosInsurgency, false, out SpawnableWaveBase wave))
            WaveManager.InitiateRespawn(wave);
#elif SERVER_GE_10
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

    /// <summary>
    /// Gets a value indicating whether the running version decides respawn waves with tickets (v10-v11, v14+): each
    /// team has a whole number of tickets that waves use up. On v14+ these are the respawn tokens of the team's main
    /// wave (mini waves do not use them).
    /// </summary>
    public static bool SupportsTickets => VersionSupport.IsSupported(GameFeature.RespawnTickets);

    /// <summary>
    /// Gets a value indicating whether the running version decides respawn waves with tokens (v12-v13): teams earn
    /// fractional tokens from gameplay and the dominating team gets the next wave. Not interchangeable with tickets.
    /// </summary>
    public static bool SupportsTokens => VersionSupport.IsSupported(GameFeature.RespawnTokens);

    /// <summary>
    /// Gets the respawn tickets of a team (v10-v11, v14+).
    /// </summary>
    /// <param name="team"><see cref="Enums.Team.FoundationForces"/> or <see cref="Enums.Team.ChaosInsurgency"/>.</param>
    /// <returns>The tickets, or 0 when unsupported.</returns>
    public static int GetTickets(Enums.Team team)
    {
#if SERVER_GE_10 && SERVER_LE_11
        return RespawnTickets.Singleton != null && TryGetSpawnableTeam(team, out SpawnableTeamType type)
            ? RespawnTickets.Singleton.GetAvailableTickets(type)
            : 0;
#elif SERVER_GE_14
        return TryGetWave(team, false, out SpawnableWaveBase wave) && wave is ILimitedWave limited ? limited.RespawnTokens : 0;
#else
        VersionSupport.Report(GameFeature.RespawnTickets, "Respawn.GetTickets");
        return 0;
#endif
    }

    /// <summary>
    /// Adds respawn tickets to a team (v10-v11, v14+); a negative amount removes them.
    /// </summary>
    /// <param name="team"><see cref="Enums.Team.FoundationForces"/> or <see cref="Enums.Team.ChaosInsurgency"/>.</param>
    /// <param name="amount">The tickets to add.</param>
    /// <param name="overrideLocks">Whether to grant even while the game locks tickets (v10-v11).</param>
    /// <returns><see langword="true"/> if granted.</returns>
    public static bool GrantTickets(Enums.Team team, int amount, bool overrideLocks = false)
    {
#if SERVER_GE_10 && SERVER_LE_11
        return RespawnTickets.Singleton != null && TryGetSpawnableTeam(team, out SpawnableTeamType type)
            && RespawnTickets.Singleton.GrantTickets(type, amount, overrideLocks);
#elif SERVER_GE_14
        return SetTickets(team, GetTickets(team) + amount);
#else
        return VersionSupport.Report(GameFeature.RespawnTickets, "Respawn.GrantTickets");
#endif
    }

    /// <summary>
    /// Sets the respawn tickets of a team (v10-v11, v14+).
    /// </summary>
    /// <param name="team"><see cref="Enums.Team.FoundationForces"/> or <see cref="Enums.Team.ChaosInsurgency"/>.</param>
    /// <param name="amount">The new ticket count.</param>
    /// <returns><see langword="true"/> if set.</returns>
    public static bool SetTickets(Enums.Team team, int amount)
    {
#if SERVER_GE_10 && SERVER_LE_11
        return GrantTickets(team, Mathf.Max(0, amount) - GetTickets(team), true);
#elif SERVER_GE_14
        if (!TryGetWave(team, false, out SpawnableWaveBase wave) || wave is not ILimitedWave limited)
            return false;

        limited.RespawnTokens = Mathf.Max(0, amount);
        WaveUpdateMessage.ServerSendUpdate(wave, UpdateMessageFlags.Tokens);
        return true;
#else
        return VersionSupport.Report(GameFeature.RespawnTickets, "Respawn.SetTickets");
#endif
    }

    /// <summary>
    /// Gets the respawn tokens of a team (v12-v13).
    /// </summary>
    /// <param name="team"><see cref="Enums.Team.FoundationForces"/> or <see cref="Enums.Team.ChaosInsurgency"/>.</param>
    /// <returns>The tokens, or 0 when unsupported.</returns>
    public static float GetTokens(Enums.Team team)
    {
#if SERVER_GE_12 && SERVER_LE_13
        if (!TryGetSpawnableTeam(team, out SpawnableTeamType type))
            return 0f;

        RespawnTokensManager.TokenCounter counter = RespawnTokensManager.Counters.FirstOrDefault(c => c.Team == type);
        return counter != null ? counter.Amount : 0f;
#else
        VersionSupport.Report(GameFeature.RespawnTokens, "Respawn.GetTokens");
        return 0f;
#endif
    }

    /// <summary>
    /// Adds respawn tokens to a team (v12-v13).
    /// </summary>
    /// <param name="team"><see cref="Enums.Team.FoundationForces"/> or <see cref="Enums.Team.ChaosInsurgency"/>.</param>
    /// <param name="tokens">The tokens to add.</param>
    /// <returns><see langword="true"/> if granted.</returns>
    public static bool GrantTokens(Enums.Team team, float tokens)
    {
#if SERVER_GE_12 && SERVER_LE_13
        if (!TryGetSpawnableTeam(team, out SpawnableTeamType type))
            return false;

        RespawnTokensManager.GrantTokens(type, tokens);
        return true;
#else
        return VersionSupport.Report(GameFeature.RespawnTokens, "Respawn.GrantTokens");
#endif
    }

    /// <summary>
    /// Removes respawn tokens from a team (v12-v13).
    /// </summary>
    /// <param name="team"><see cref="Enums.Team.FoundationForces"/> or <see cref="Enums.Team.ChaosInsurgency"/>.</param>
    /// <param name="tokens">The tokens to remove.</param>
    /// <returns><see langword="true"/> if removed.</returns>
    public static bool RemoveTokens(Enums.Team team, float tokens)
    {
#if SERVER_GE_12 && SERVER_LE_13
        if (!TryGetSpawnableTeam(team, out SpawnableTeamType type))
            return false;

        RespawnTokensManager.RemoveTokens(type, tokens);
        return true;
#else
        return VersionSupport.Report(GameFeature.RespawnTokens, "Respawn.RemoveTokens");
#endif
    }

    /// <summary>
    /// Resets every team's respawn tokens to the round-start values (v12-v13).
    /// </summary>
    public static void ResetTokens()
    {
#if SERVER_GE_12 && SERVER_LE_13
        RespawnTokensManager.ResetTokens();
#else
        VersionSupport.Report(GameFeature.RespawnTokens, "Respawn.ResetTokens");
#endif
    }

    /// <summary>
    /// Gets a team's share of all tokens, 0–1 (v12-v13).
    /// </summary>
    /// <param name="team"><see cref="Enums.Team.FoundationForces"/> or <see cref="Enums.Team.ChaosInsurgency"/>.</param>
    /// <returns>The dominance, or 0 when unsupported.</returns>
    public static float GetDominance(Enums.Team team)
    {
#if SERVER_GE_12 && SERVER_LE_13
        return TryGetSpawnableTeam(team, out SpawnableTeamType type) ? RespawnTokensManager.GetTeamDominance(type) : 0f;
#else
        VersionSupport.Report(GameFeature.RespawnDominance, "Respawn.GetDominance");
        return 0f;
#endif
    }

    /// <summary>
    /// Sets a team's share of all tokens, 0–1; the other teams share the rest (v12-v13).
    /// </summary>
    /// <param name="team"><see cref="Enums.Team.FoundationForces"/> or <see cref="Enums.Team.ChaosInsurgency"/>.</param>
    /// <param name="dominance">The share.</param>
    /// <returns><see langword="true"/> if set.</returns>
    public static bool ForceDominance(Enums.Team team, float dominance)
    {
#if SERVER_GE_12 && SERVER_LE_13
        if (!TryGetSpawnableTeam(team, out SpawnableTeamType type))
            return false;

        RespawnTokensManager.ForceTeamDominance(type, Mathf.Clamp01(dominance));
        return true;
#else
        return VersionSupport.Report(GameFeature.RespawnDominance, "Respawn.ForceDominance");
#endif
    }

    /// <summary>
    /// Gets the team with the most tokens, which gets the next wave (v12-v13).
    /// </summary>
    public static Enums.Team DominatingTeam
    {
        get
        {
#if SERVER_GE_12 && SERVER_LE_13
            return RespawnTokensManager.DominatingTeam switch
            {
                SpawnableTeamType.NineTailedFox => Enums.Team.FoundationForces,
                SpawnableTeamType.ChaosInsurgency => Enums.Team.ChaosInsurgency,
                _ => Enums.Team.None,
            };
#else
            VersionSupport.Report(GameFeature.RespawnDominance, "Respawn.DominatingTeam");
            return Enums.Team.None;
#endif
        }
    }

#if SERVER_GE_14
    private static Enums.Team FromFaction(Faction faction) => faction switch
    {
        Faction.FoundationStaff => Enums.Team.FoundationForces,
        Faction.FoundationEnemy => Enums.Team.ChaosInsurgency,
        _ => Enums.Team.None,
    };

    private static bool TryGetWave(Enums.Team team, bool miniWave, out SpawnableWaveBase wave)
    {
        wave = null;
        Faction faction;
        if (team == Enums.Team.FoundationForces)
            faction = Faction.FoundationStaff;
        else if (team == Enums.Team.ChaosInsurgency)
            faction = Faction.FoundationEnemy;
        else
            return false;

        foreach (SpawnableWaveBase candidate in WaveManager.Waves)
        {
            if (candidate.TargetFaction == faction && candidate is IMiniWave == miniWave)
            {
                wave = candidate;
                return true;
            }
        }

        return false;
    }
#elif SERVER_GE_10
    private static bool TryGetSpawnableTeam(Enums.Team team, out SpawnableTeamType type)
    {
        if (team == Enums.Team.FoundationForces)
            type = SpawnableTeamType.NineTailedFox;
        else if (team == Enums.Team.ChaosInsurgency)
            type = SpawnableTeamType.ChaosInsurgency;
        else
            type = SpawnableTeamType.None;

        return type != SpawnableTeamType.None;
    }
#endif
}
