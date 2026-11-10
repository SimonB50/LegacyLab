using System;

using LegacyLab.API.Events.EventArgs.Decontamination;

namespace LegacyLab.API.Events;

public class DecontaminationEvents
{
    public static event Action<DecontaminatingEventArgs> Decontaminating;

    public static event Action<DecontaminatedEventArgs> Decontaminated;

    public static event Action<DecontaminationAnnouncingEventArgs> Announcing;

    public static void OnDecontaminating(DecontaminatingEventArgs ev) => Decontaminating.InvokeSafely(ev);

    public static void OnDecontaminated(DecontaminatedEventArgs ev) => Decontaminated.InvokeSafely(ev);

    public static void OnAnnouncing(DecontaminationAnnouncingEventArgs ev) => Announcing.InvokeSafely(ev);
}
