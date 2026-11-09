using LegacyLab.API.Events.EventArgs.Round;

namespace LegacyLab.API.Events;

public partial class EventModule
{
    public virtual void OnRoundStarting(RoundStartingEventArgs ev)
    {
    }

    public virtual void OnRoundStarted(RoundStartedEventArgs ev)
    {
    }

    public virtual void OnRoundEnding(RoundEndingEventArgs ev)
    {
    }

    public virtual void OnRoundEnded(RoundEndedEventArgs ev)
    {
    }

    public virtual void OnRestartingRound(RestartingRoundEventArgs ev)
    {
    }

    public virtual void OnRespawningTeam(RespawningTeamEventArgs ev)
    {
    }
}
