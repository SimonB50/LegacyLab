using System;

using LegacyLab.API.Events.EventArgs.Warhead;

namespace LegacyLab.API.Events;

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

    public static void OnStarting(StartingWarheadEventArgs ev) => Starting.InvokeSafely(ev);

    public static void OnStarted(StartedWarheadEventArgs ev) => Started.InvokeSafely(ev);

    public static void OnStopping(StoppingWarheadEventArgs ev) => Stopping.InvokeSafely(ev);

    public static void OnStopped(StoppedWarheadEventArgs ev) => Stopped.InvokeSafely(ev);

    public static void OnDetonating(DetonatingWarheadEventArgs ev) => Detonating.InvokeSafely(ev);

    public static void OnDetonated(DetonatedWarheadEventArgs ev) => Detonated.InvokeSafely(ev);

    public static void OnChangingLever(ChangingWarheadLeverEventArgs ev) => ChangingLever.InvokeSafely(ev);

    public static void OnChangingButton(ChangingWarheadButtonEventArgs ev) => ChangingButton.InvokeSafely(ev);
}
