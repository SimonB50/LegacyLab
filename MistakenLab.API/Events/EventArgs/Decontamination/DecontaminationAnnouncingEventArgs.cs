namespace MistakenLab.API.Events.EventArgs.Decontamination;

public class DecontaminationAnnouncingEventArgs : System.EventArgs
{
    public int Phase { get; }

    public bool IsGlobal { get; }

    public bool IsAllowed { get; set; } = true;

    public DecontaminationAnnouncingEventArgs(int phase, bool isGlobal, bool isAllowed = true)
    {
        this.Phase = phase;
        this.IsGlobal = isGlobal;
        this.IsAllowed = isAllowed;
    }
}
