using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Intercom;

public class IntercomSpeakingEventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public bool IsAllowed { get; set; } = true;

    public IntercomSpeakingEventArgs(PlayerWrapper player)
    {
        this.Player = player;
    }
}
