using System;

using MistakenLab.API.Events.EventArgs.Decontamination;

namespace MistakenLab.API.Events;

public class DecontaminationEvents
{
    public static event Action<DecontaminatingEventArgs> Decontaminating;

    public static event Action<DecontaminatedEventArgs> Decontaminated;

    public static event Action<DecontaminationAnnouncingEventArgs> Announcing;

    public static void OnDecontaminating(DecontaminatingEventArgs ev) => Decontaminating?.Invoke(ev);

    public static void OnDecontaminated(DecontaminatedEventArgs ev) => Decontaminated?.Invoke(ev);

    public static void OnAnnouncing(DecontaminationAnnouncingEventArgs ev) => Announcing?.Invoke(ev);
}
