namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerUnmutingEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public Features.Wrappers.Player Issuer { get; }

    public bool IsIntercom { get; }

    public bool IsAllowed { get; set; } = true;

    public string Response { get; set; } = "Action cancelled by plugin.";

    public PlayerUnmutingEventArgs(Features.Wrappers.Player player, Features.Wrappers.Player issuer = null, bool isIntercom = false)
    {
        Player = player;
        Issuer = issuer;
        IsIntercom = isIntercom;
    }
}
