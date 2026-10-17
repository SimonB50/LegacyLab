namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerLeftEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public PlayerLeftEventArgs(Features.Wrappers.Player player)
    {
        Player = player;
    }
}
