using LegacyLab.API.Events.EventArgs.Decontamination;

namespace LegacyLab.API.Events;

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
