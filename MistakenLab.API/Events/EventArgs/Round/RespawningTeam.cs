using System;

namespace MistakenLab.API.Events.EventArgs.Round;

public class RespawningTeamEventArgs : System.EventArgs
{
    public RespawningTeamEventArgs(Enums.Team team, bool isAllowed = true)
    {
        Team = team ?? throw new ArgumentNullException(nameof(team));
        IsAllowed = isAllowed;
    }

    public Enums.Team Team { get; set; }

    public bool IsAllowed { get; set; }
}
