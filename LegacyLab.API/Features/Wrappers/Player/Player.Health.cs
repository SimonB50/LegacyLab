using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

#if SERVER_GE_11
using PlayerStatsSystem;
#endif

using UnityEngine;

namespace LegacyLab.API.Features.Wrappers;

public partial class Player
{
    public bool IsGodModeEnabled
    {
        get
        {
#if SERVER_LE_6
            return _isGodModeEnabled;
#elif SERVER_GE_7
            return CharacterClassManager != null && CharacterClassManager.GodMode;
#endif
        }

        set
        {
#if SERVER_LE_6
            _isGodModeEnabled = value;
#elif SERVER_GE_7
            if (CharacterClassManager != null)
                CharacterClassManager.GodMode = value;
#endif
        }
    }

    public int MaxHP
    {
#if SERVER_LE_10
        get => PlayerStats != null ? PlayerStats.maxHP : 0;
#elif SERVER_GE_11
        get => PlayerStats != null ? (int)PlayerStats.GetModule<HealthStat>().MaxValue : 0;
#endif
    }

    public float Health
    {
        get
        {
#if SERVER_LE_9
            return PlayerStats != null ? PlayerStats.health : 0f;
#elif SERVER_IS_10
            return PlayerStats != null ? PlayerStats.Health : 0f;
#elif SERVER_GE_11
            return PlayerStats != null ? PlayerStats.GetModule<HealthStat>().CurValue : 0f;
#endif
        }

        set
        {
#if SERVER_LE_10
            PlayerStats?.SetHPAmount(Mathf.RoundToInt(value));
#elif SERVER_GE_11
            if (PlayerStats != null)
                PlayerStats.GetModule<HealthStat>().CurValue = value;
#endif
        }
    }

    public bool IsAlive => Team != Enums.Team.Dead;

    public bool IsDead => !IsAlive;

#if SERVER_GE_11
    /// <summary>
    /// Gets the stats module.
    /// </summary>
    /// <typeparam name="T">The type of the stat module.</typeparam>
    /// <returns>The stat module.</returns>
    public T GetStatModule<T>()
        where T : StatBase => ReferenceHub.playerStats.GetModule<T>();
#endif
}
