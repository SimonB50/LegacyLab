namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerJoinedEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public PlayerJoinedEventArgs(Features.Wrappers.Player player)
    {
        Player = player;
    }
}
