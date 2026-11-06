using System;

using MistakenLab.API.Events.EventArgs.Round;

namespace MistakenLab.API.Events;

public class RoundEvents
{
    public static event Action WaitingForPlayers;

    public static event Action<RoundStartingEventArgs> Starting;

    public static event Action<RoundStartedEventArgs> Started;

    public static event Action<RoundEndingEventArgs> Ending;

    public static event Action<RoundEndedEventArgs> Ended;

    public static event Action<RestartingRoundEventArgs> Restarting;

    public static event Action<RespawningTeamEventArgs> RespawningTeam;

    public static void OnWaitingForPlayers() => WaitingForPlayers?.Invoke();

    public static void OnStarting(RoundStartingEventArgs ev) => Starting?.Invoke(ev);

    public static void OnStarted(RoundStartedEventArgs ev) => Started?.Invoke(ev);

    public static void OnEnding(RoundEndingEventArgs ev) => Ending?.Invoke(ev);

    public static void OnEnded(RoundEndedEventArgs ev) => Ended?.Invoke(ev);

    public static void OnRestarting(RestartingRoundEventArgs ev) => Restarting?.Invoke(ev);

    public static void OnRespawningTeam(RespawningTeamEventArgs ev) => RespawningTeam?.Invoke(ev);
}
