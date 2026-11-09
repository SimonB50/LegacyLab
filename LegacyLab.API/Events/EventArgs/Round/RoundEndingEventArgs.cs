using LegacyLab.API.Enums;

namespace LegacyLab.API.Events.EventArgs.Round;

public class RoundEndingEventArgs
{
    public LeadingTeam LeadingTeam { get; set; }

    public bool IsAllowed { get; set; } = true;

    public RoundEndingEventArgs(LeadingTeam leadingTeam)
    {
        LeadingTeam = leadingTeam;
    }
}
