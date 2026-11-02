using System;

using MistakenLab.API.Events.EventArgs.Warhead;

namespace MistakenLab.API.Events;

public class WarheadEvents
{
    public static event Action<StartingWarheadEventArgs> Starting;

    public static event Action<StartedWarheadEventArgs> Started;

    public static event Action<StoppingWarheadEventArgs> Stopping;

    public static event Action<StoppedWarheadEventArgs> Stopped;

    public static event Action<DetonatingWarheadEventArgs> Detonating;

    public static event Action<DetonatedWarheadEventArgs> Detonated;

    public static event Action<ChangingWarheadLeverEventArgs> ChangingLever;

    public static event Action<ChangingWarheadButtonEventArgs> ChangingButton;

    public static void OnStarting(StartingWarheadEventArgs ev) => Starting?.Invoke(ev);

    public static void OnStarted(StartedWarheadEventArgs ev) => Started?.Invoke(ev);

    public static void OnStopping(StoppingWarheadEventArgs ev) => Stopping?.Invoke(ev);

    public static void OnStopped(StoppedWarheadEventArgs ev) => Stopped?.Invoke(ev);

    public static void OnDetonating(DetonatingWarheadEventArgs ev) => Detonating?.Invoke(ev);

    public static void OnDetonated(DetonatedWarheadEventArgs ev) => Detonated?.Invoke(ev);

    public static void OnChangingLever(ChangingWarheadLeverEventArgs ev) => ChangingLever?.Invoke(ev);

    public static void OnChangingButton(ChangingWarheadButtonEventArgs ev) => ChangingButton?.Invoke(ev);
}
