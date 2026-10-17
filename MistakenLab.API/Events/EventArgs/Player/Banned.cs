namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerBannedEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public int Duration { get; }

    public string Reason { get; }

    public PlayerBannedEventArgs(Features.Wrappers.Player player, int duration, string reason)
    {
        Player = player;
        Duration = duration;
        Reason = reason;
    }
}
