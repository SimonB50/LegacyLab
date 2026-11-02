using MistakenLab.API.Events.EventArgs.Decontamination;

namespace MistakenLab.API.Events;

public partial class EventModule
{
    public virtual void OnDecontaminating(DecontaminatingEventArgs ev)
    {
    }

    public virtual void OnDecontaminated(DecontaminatedEventArgs ev)
    {
    }

    public virtual void OnDecontaminationAnnouncing(DecontaminationAnnouncingEventArgs ev)
    {
    }
}
