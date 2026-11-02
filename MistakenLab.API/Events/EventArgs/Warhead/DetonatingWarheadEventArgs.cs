namespace MistakenLab.API.Events.EventArgs.Warhead;

public class DetonatingWarheadEventArgs : System.EventArgs
{
    public bool IsAllowed { get; set; } = true;

    public DetonatingWarheadEventArgs()
    {
    }
}
