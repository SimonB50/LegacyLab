namespace MistakenLab.API.Events.EventArgs.Decontamination;

public class DecontaminatingEventArgs : System.EventArgs
{
    public bool IsAllowed { get; set; } = true;

    public DecontaminatingEventArgs(bool isAllowed = true)
    {
        this.IsAllowed = isAllowed;
    }
}
