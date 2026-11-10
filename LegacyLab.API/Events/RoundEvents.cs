using System;

using LegacyLab.API.Events.EventArgs.Round;

namespace LegacyLab.API.Events;

public class RoundEvents
{
    public static event Action WaitingForPlayers;

    public static event Action<RoundStartingEventArgs> Starting;

    public static event Action<RoundStartedEventArgs> Started;

    public static event Action<RoundEndingEventArgs> Ending;

    public static event Action<RoundEndedEventArgs> Ended;

    public static event Action<RestartingRoundEventArgs> Restarting;

    public static event Action<RespawningTeamEventArgs> RespawningTeam;

    public static void OnWaitingForPlayers() => WaitingForPlayers.InvokeSafely();

    public static void OnStarting(RoundStartingEventArgs ev) => Starting.InvokeSafely(ev);

    public static void OnStarted(RoundStartedEventArgs ev) => Started.InvokeSafely(ev);

    public static void OnEnding(RoundEndingEventArgs ev) => Ending.InvokeSafely(ev);

    public static void OnEnded(RoundEndedEventArgs ev) => Ended.InvokeSafely(ev);

    public static void OnRestarting(RestartingRoundEventArgs ev) => Restarting.InvokeSafely(ev);

    public static void OnRespawningTeam(RespawningTeamEventArgs ev) => RespawningTeam.InvokeSafely(ev);
}
