namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerBanningEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public int Duration { get; }

    public string Reason { get; }

    public bool IsAllowed { get; set; } = true;

    public string Response { get; set; } = "Action cancelled by plugin.";

    public PlayerBanningEventArgs(Features.Wrappers.Player player, int duration, string reason)
    {
        Player = player;
        Duration = duration;
        Reason = reason;
    }
}
