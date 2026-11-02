using MistakenLab.API.Events.EventArgs.Warhead;

namespace MistakenLab.API.Events;

public partial class EventModule
{
    public virtual void OnStartingWarhead(StartingWarheadEventArgs ev)
    {
    }

    public virtual void OnStartedWarhead(StartedWarheadEventArgs ev)
    {
    }

    public virtual void OnStoppingWarhead(StoppingWarheadEventArgs ev)
    {
    }

    public virtual void OnStoppedWarhead(StoppedWarheadEventArgs ev)
    {
    }

    public virtual void OnDetonatingWarhead(DetonatingWarheadEventArgs ev)
    {
    }

    public virtual void OnDetonatedWarhead(DetonatedWarheadEventArgs ev)
    {
    }

    public virtual void OnChangingWarheadLever(ChangingWarheadLeverEventArgs ev)
    {
    }

    public virtual void OnChangingWarheadButton(ChangingWarheadButtonEventArgs ev)
    {
    }
}
