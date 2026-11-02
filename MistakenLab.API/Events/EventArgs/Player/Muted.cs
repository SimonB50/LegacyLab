namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerMutedEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public Features.Wrappers.Player Issuer { get; }

    public bool IsIntercom { get; }

    public PlayerMutedEventArgs(Features.Wrappers.Player player, Features.Wrappers.Player issuer = null, bool isIntercom = false)
    {
        Player = player;
        Issuer = issuer;
        IsIntercom = isIntercom;
    }
}
