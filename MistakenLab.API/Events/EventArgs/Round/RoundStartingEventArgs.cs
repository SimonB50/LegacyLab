namespace MistakenLab.API.Events.EventArgs.Round;

public class RoundStartingEventArgs
{
    public bool IsAllowed { get; set; } = true;

    public RoundStartingEventArgs()
    {
    }
}
