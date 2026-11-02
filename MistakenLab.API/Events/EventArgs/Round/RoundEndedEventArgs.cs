using System;

using MistakenLab.API.Enums;

namespace MistakenLab.API.Events.EventArgs.Round;

public class RoundEndedEventArgs
{
    public LeadingTeam LeadingTeam { get; }

    public TimeSpan Duration { get; }

    public RoundEndedEventArgs(LeadingTeam leadingTeam, TimeSpan duration)
    {
        LeadingTeam = leadingTeam;
        Duration = duration;
    }
}
