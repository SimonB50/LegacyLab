using System;

using UnityEngine;

#if SERVER_GE_11
using PlayerStatsSystem;
#endif

using LegacyLab.API.Enums;

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// Artificial health (AHP). Exists in the game since v9; v5-v8 have no AHP, so the members do nothing there
/// (<see cref="SupportsArtificialHealth"/> = <see langword="false"/>, setters log a warning once).
/// <list type="bullet">
/// <item>v9: one AHP pool; the decay is fixed by the game (0.75/s) and the client shows whole numbers (0-255).</item>
/// <item>v10: one AHP pool with networked limit, decay and efficacy (they stay set for the player until changed).</item>
/// <item>v11+: separate AHP processes, each with its own limit, decay, efficacy and sustain time.</item>
/// </list>
/// </summary>
public partial class Player
{
    /// <summary>
    /// Gets whether the running game version has artificial health (v9+).
    /// </summary>
    public static bool SupportsArtificialHealth => VersionSupport.IsSupported(GameFeature.ArtificialHealth);

#if SERVER_GE_11
    private AhpStat AhpStat => PlayerStats != null ? PlayerStats.GetModule<AhpStat>() : null;
#endif

    /// <summary>
    /// Gets or sets the player's current artificial health. Setting it replaces all AHP the player has (v11+: with
    /// one process using the game's default decay and efficacy). Always 0 before v9.
    /// </summary>
    public float ArtificialHealth
    {
        get
        {
#if SERVER_GE_11
            AhpStat stat = AhpStat;
            return stat != null ? stat.CurValue : 0f;
#elif SERVER_GE_9
            return PlayerStats != null ? PlayerStats.unsyncedArtificialHealth : 0f;
#else
            return 0f;
#endif
        }

        set
        {
#if SERVER_GE_11
            AhpStat stat = AhpStat;
            if (stat == null)
                return;

            stat._activeProcesses.Clear();
            value = Mathf.Max(0f, value);
            if (value > 0f)
                stat.ServerAddProcess(value, Mathf.Max(value, PlayerStatsSystem.AhpStat.DefaultMax), PlayerStatsSystem.AhpStat.DefaultDecay, PlayerStatsSystem.AhpStat.DefaultEfficacy, 0f, false);

            stat.CurValue = value;
#elif SERVER_GE_9
            if (PlayerStats == null)
                return;

            value = Mathf.Max(0f, value);
            if (value > PlayerStats.maxArtificialHealth)
                SetMaxArtificialHealthRaw(Mathf.CeilToInt(value));

            SetArtificialHealthRaw(value);
#else
            VersionSupport.Report(GameFeature.ArtificialHealth, "Player.ArtificialHealth");
#endif
        }
    }

    /// <summary>
    /// Gets the highest artificial health the player can currently have (v9-v10: the player's AHP limit; v11+: the
    /// highest limit among the active processes). Always 0 before v9.
    /// </summary>
    public float MaxArtificialHealth
    {
        get
        {
#if SERVER_GE_11
            AhpStat stat = AhpStat;
            return stat != null ? stat.MaxValue : 0f;
#elif SERVER_GE_9
            return PlayerStats != null ? PlayerStats.maxArtificialHealth : 0f;
#else
            return 0f;
#endif
        }
    }

    /// <summary>
    /// Adds artificial health. Parameters left <see langword="null"/> use the game's defaults (v11+) or keep the
    /// player's current values (v9-v10).
    /// </summary>
    /// <param name="amount">The AHP to add.</param>
    /// <param name="limit">The most AHP this can bring the player to (v9: default 75).</param>
    /// <param name="decay">AHP lost per second. v9 ignores it (fixed 0.75/s).</param>
    /// <param name="efficacy">The part of each hit taken by AHP, 0-1 (0.7 = 70% to AHP, 30% to HP).</param>
    /// <param name="sustain">Seconds before the AHP starts decaying. v11+ only, ignored before.</param>
    /// <param name="persistent">Whether the process stays (at 0) instead of being removed when depleted. v11+ only.</param>
    /// <returns>Whether the version supports AHP (v9+).</returns>
    /// <remarks>
    /// On v9-v10 the player has a single AHP pool, so <paramref name="limit"/>, <paramref name="decay"/> and
    /// <paramref name="efficacy"/> change the player's AHP settings until changed again (they also apply to medical
    /// items used later).
    /// </remarks>
    public bool AddArtificialHealth(float amount, float? limit = null, float? decay = null, float? efficacy = null, float sustain = 0f, bool persistent = false)
    {
#if SERVER_GE_11
        AhpStat stat = AhpStat;
        if (stat == null)
            return true;

        stat.ServerAddProcess(amount, limit ?? PlayerStatsSystem.AhpStat.DefaultMax, decay ?? PlayerStatsSystem.AhpStat.DefaultDecay, Mathf.Clamp01(efficacy ?? PlayerStatsSystem.AhpStat.DefaultEfficacy), sustain, persistent);
        return true;
#elif SERVER_GE_9
        if (PlayerStats == null)
            return true;

        if (limit.HasValue)
            SetMaxArtificialHealthRaw(Mathf.Max(0, Mathf.CeilToInt(limit.Value)));

        if (efficacy.HasValue)
        {
#if SERVER_IS_10
            PlayerStats.NetworkartificialNormalRatio = Mathf.Clamp01(efficacy.Value);
#else
            PlayerStats.artificialNormalRatio = Mathf.Clamp01(efficacy.Value);
#endif
        }

#if SERVER_IS_10
        if (decay.HasValue)
            PlayerStats.NetworkartificialHpDecay = Mathf.Max(0f, decay.Value);
#endif

        float max = PlayerStats.maxArtificialHealth;
        SetArtificialHealthRaw(Mathf.Clamp(PlayerStats.unsyncedArtificialHealth + amount, 0f, max));
        return true;
#else
        return VersionSupport.Report(GameFeature.ArtificialHealth, "Player.AddArtificialHealth");
#endif
    }

    /// <summary>
    /// Removes all of the player's artificial health.
    /// </summary>
    /// <returns>Whether the version supports AHP (v9+).</returns>
    public bool ClearArtificialHealth()
    {
        if (!SupportsArtificialHealth)
            return VersionSupport.Report(GameFeature.ArtificialHealth, "Player.ClearArtificialHealth");

        ArtificialHealth = 0f;
        return true;
    }

#if SERVER_GE_9 && SERVER_LE_10
    private void SetArtificialHealthRaw(float value)
    {
        PlayerStats.unsyncedArtificialHealth = value;
#if SERVER_IS_9
        PlayerStats.NetworksyncArtificialHealth = (byte)Math.Min(255, (int)value);
#else
        PlayerStats.NetworksyncArtificialHealth = value;
#endif
    }

    private void SetMaxArtificialHealthRaw(int value)
    {
#if SERVER_IS_9
        PlayerStats.maxArtificialHealth = value;
#else
        PlayerStats.NetworkmaxArtificialHealth = value;
#endif
    }
#endif
}
