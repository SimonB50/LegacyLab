using System;
using System.Diagnostics;

using HarmonyLib;

using MistakenLab.API.Features;

using UnityEngine;

namespace MistakenLab.API.Features.Wrappers;

public static class Round
{
#if SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
    private static readonly System.Reflection.FieldInfo RoundEndedField = AccessTools.Field(typeof(RoundSummary), "roundEnded");
#endif

    private static int internalUptimeRounds = 1;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
    private static bool customRoundLock;
    private static bool customLobbyLock;
#endif

#if SERVER_IS_6
    private static RoundSummary cachedSummary;
#endif

    internal static bool IsEndedInternal { get; set; }

    internal static Stopwatch Stopwatch { get; } = new();

    public static RoundSummary Summary
    {
        get
        {
#if SERVER_IS_5
            return RoundSummary.host;
#elif SERVER_IS_6
            if (cachedSummary == null)
            {
                cachedSummary = UnityEngine.Object.FindObjectOfType<RoundSummary>();
            }

            return cachedSummary;
#else
            return RoundSummary.singleton;
#endif
        }
    }

    public static bool IsStarted
    {
        get
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
            if (RoundStart.singleton != null && RoundStart.singleton.info == "started")
            {
                return true;
            }

            if (PlayerManager.localPlayer != null)
            {
                var ccm = PlayerManager.localPlayer.GetComponent<CharacterClassManager>();
                if (ccm != null && ccm.roundStarted)
                {
                    return true;
                }
            }

            return Stopwatch.IsRunning && !IsEnded;
#elif SERVER_IS_9 || SERVER_IS_10
            if (GameCore.RoundStart.singleton != null && GameCore.RoundStart.singleton.Timer == -1)
            {
                return true;
            }

            if (PlayerManager.localPlayer != null)
            {
                var ccm = PlayerManager.localPlayer.GetComponent<CharacterClassManager>();
                if (ccm != null && ccm.RoundStarted)
                {
                    return true;
                }
            }

            return Stopwatch.IsRunning && !IsEnded;
#elif SERVER_IS_11
            if (GameCore.RoundStart.singleton != null && GameCore.RoundStart.singleton.Timer == -1)
            {
                return true;
            }

            return Stopwatch.IsRunning && !IsEnded;
#elif SERVER_IS_12 || SERVER_IS_13
            return GameCore.RoundStart.RoundStarted;
#endif
        }
    }

    public static bool IsEnded
    {
        get
        {
#if SERVER_IS_11
            return (Summary != null && Summary.RoundEnded) || IsEndedInternal;
#elif SERVER_IS_12 || SERVER_IS_13
            return RoundSummary.SummaryActive || IsEndedInternal;
#else
            return IsEndedInternal;
#endif
        }
    }

    public static bool IsLobby
    {
        get
        {
            return !IsStarted && !IsEnded;
        }
    }

    public static TimeSpan Duration
    {
        get
        {
#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return GameCore.RoundStart.RoundLength;
#elif SERVER_IS_9 || SERVER_IS_10
            return GameCore.RoundStart.RoundLenght;
#else
            return Stopwatch.Elapsed;
#endif
        }
    }

    public static short LobbyTimeRemaining
    {
        get
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
            if (RoundStart.singleton != null && short.TryParse(RoundStart.singleton.Networkinfo, out short val))
            {
                return val;
            }

            return -1;
#else
            return GameCore.RoundStart.singleton != null ? GameCore.RoundStart.singleton.NetworkTimer : (short)-1;
#endif
        }
    }

    public static bool RoundLock
    {
        get
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
            return customRoundLock;
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return RoundSummary.RoundLock;
#endif
        }

        set
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
            customRoundLock = value;
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            RoundSummary.RoundLock = value;
#endif
        }
    }

    public static bool LobbyLock
    {
        get
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
            return customLobbyLock;
#else
            return GameCore.RoundStart.LobbyLock;
#endif
        }

        set
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
            customLobbyLock = value;
            if (value && RoundStart.singleton != null && RoundStart.singleton.info != "started")
            {
                RoundStart.singleton.Networkinfo = "20";
            }
#else
            GameCore.RoundStart.LobbyLock = value;
#endif
        }
    }

    public static int RoundNumber
    {
        get
        {
#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return RoundRestarting.RoundRestart.UptimeRounds;
#else
            return internalUptimeRounds;
#endif
        }
    }

    public static int Kills
    {
        get
        {
#if SERVER_IS_5
            return Summary?.summary?.scp_frags ?? 0;
#elif SERVER_IS_6 || SERVER_IS_7
            return RoundSummary.kills_by_scp;
#else
            return RoundSummary.Kills;
#endif
        }
    }

    public static int EscapedClassD
    {
        get
        {
#if SERVER_IS_5
            return Summary?.summary?.classD_escaped ?? 0;
#elif SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            return RoundSummary.escaped_ds;
#else
            return RoundSummary.EscapedClassD;
#endif
        }
    }

    public static int EscapedScientists
    {
        get
        {
#if SERVER_IS_5
            return Summary?.summary?.scientists_escaped ?? 0;
#elif SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            return RoundSummary.escaped_scientists;
#else
            return RoundSummary.EscapedScientists;
#endif
        }
    }

    public static int SurvivingSCPs
    {
        get
        {
#if SERVER_IS_5
            return Summary?.summary?.scp_alive ?? 0;
#elif SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            return 0;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return RoundSummary.SurvivingSCPs;
#endif
        }
    }

    public static int Zombies
    {
        get
        {
#if SERVER_IS_5
            return 0;
#elif SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            return RoundSummary.changed_into_zombies;
#else
            return RoundSummary.ChangedIntoZombies;
#endif
        }
    }

    public static void Start()
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        if (PlayerManager.localPlayer != null)
        {
            var ccm = PlayerManager.localPlayer.GetComponent<CharacterClassManager>();
            ccm?.ForceRoundStart();
        }
#else
        CharacterClassManager.ForceRoundStart();
#endif
    }

    public static void End()
    {
#if SERVER_IS_5
        if (Summary != null)
        {
            Summary.CheckForEnding();
        }
#elif SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        if (Summary != null)
        {
            RoundEndedField?.SetValue(Summary, true);
        }
#else
        Summary?.ForceEnd();
#endif
    }

    public static void Restart()
    {
#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        RoundRestarting.RoundRestart.InitiateRoundRestart();
#else
        if (PlayerManager.localPlayer != null)
        {
            PlayerManager.localPlayer.GetComponent<PlayerStats>()?.Roundrestart();
        }
#endif
    }

    internal static void OnWaitingForPlayers()
    {
        IsEndedInternal = false;
        Stopwatch.Reset();
#if SERVER_IS_6
        cachedSummary = null;
#endif
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        customRoundLock = false;
        customLobbyLock = false;
#endif
    }

    internal static void OnRoundStarted()
    {
        IsEndedInternal = false;
        internalUptimeRounds++;
        Stopwatch.Reset();
        Stopwatch.Start();
    }

    internal static void OnRoundEnded()
    {
        IsEndedInternal = true;
        Stopwatch.Stop();
    }

    internal static void OnRestartingRound()
    {
        IsEndedInternal = false;
        Stopwatch.Reset();
    }
}
