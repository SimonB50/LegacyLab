using System;

using LegacyLab.API.Events.EventArgs.Scp;
using LegacyLab.API.Features;

namespace LegacyLab.API.Events;

public class ScpEvents
{
    public static event Action<Scp049RevivingEventArgs> Scp049Reviving;

    public static event Action<Scp096EnragingEventArgs> Scp096Enraging;

    public static event Action<Scp096RageEndedEventArgs> Scp096RageEnded;

    [SupportedVersions(5, 11)]
    public static event Action<Scp106ContainingEventArgs> Scp106Containing;

    [SupportedVersions(8)]
    public static event Action<Scp079GainingExperienceEventArgs> Scp079GainingExperience;

    [SupportedVersions(8)]
    public static event Action<Scp079GainingLevelEventArgs> Scp079GainingLevel;

    [SupportedVersions(8)]
    public static event Action<Scp079InteractingDoorEventArgs> Scp079InteractingDoor;

    [SupportedVersions(8)]
    public static event Action<Scp079LockingDoorEventArgs> Scp079LockingDoor;

    [SupportedVersions(8)]
    public static event Action<Scp079InteractingTeslaEventArgs> Scp079InteractingTesla;

    [SupportedVersions(8)]
    public static event Action<Scp079InteractingElevatorEventArgs> Scp079InteractingElevator;

    [SupportedVersions(8)]
    public static event Action<Scp079LockingDownEventArgs> Scp079LockingDown;

    [SupportedVersions(8, 11)]
    public static event Action<Scp079UsingSpeakerEventArgs> Scp079UsingSpeaker;

    [SupportedVersions(5, 11)]
    public static event Action<Scp106CreatingPortalEventArgs> Scp106CreatingPortal;

    [SupportedVersions(6, 11)]
    public static event Action<Scp106TeleportingEventArgs> Scp106Teleporting;

    [SupportedVersions(12)]
    public static event Action<Scp106UsingHuntersAtlasEventArgs> Scp106UsingHuntersAtlas;

    [SupportedVersions(12)]
    public static event Action<Scp106StalkingEventArgs> Scp106Stalking;

    [SupportedVersions(10)]
    public static event Action<Scp096AddingTargetEventArgs> Scp096AddingTarget;

    [SupportedVersions(10)]
    public static event Action<Scp096ChargingEventArgs> Scp096Charging;

    [SupportedVersions(10)]
    public static event Action<Scp096PryingGateEventArgs> Scp096PryingGate;

    [SupportedVersions(11)]
    public static event Action<Scp173PlacingTantrumEventArgs> Scp173PlacingTantrum;

    [SupportedVersions(11)]
    public static event Action<Scp173UsingBreakneckEventArgs> Scp173UsingBreakneck;

    [SupportedVersions(11)]
    public static event Action<Scp173BlinkingEventArgs> Scp173Blinking;

    [SupportedVersions(12)]
    public static event Action<Scp939PlacingAmnesticCloudEventArgs> Scp939PlacingAmnesticCloud;

    [SupportedVersions(12)]
    public static event Action<Scp939LungingEventArgs> Scp939Lunging;

    [SupportedVersions(12)]
    public static event Action<Scp049UsingSenseEventArgs> Scp049UsingSense;

    [SupportedVersions(12)]
    public static event Action<Scp049UsingCallEventArgs> Scp049UsingCall;

    public static void OnScp049Reviving(Scp049RevivingEventArgs ev) => Scp049Reviving.InvokeSafely(ev);

    public static void OnScp096Enraging(Scp096EnragingEventArgs ev) => Scp096Enraging.InvokeSafely(ev);

    public static void OnScp096RageEnded(Scp096RageEndedEventArgs ev) => Scp096RageEnded.InvokeSafely(ev);

    public static void OnScp106Containing(Scp106ContainingEventArgs ev) => Scp106Containing.InvokeSafely(ev);

    public static void OnScp079GainingExperience(Scp079GainingExperienceEventArgs ev) => Scp079GainingExperience.InvokeSafely(ev);

    public static void OnScp079GainingLevel(Scp079GainingLevelEventArgs ev) => Scp079GainingLevel.InvokeSafely(ev);

    public static void OnScp079InteractingDoor(Scp079InteractingDoorEventArgs ev) => Scp079InteractingDoor.InvokeSafely(ev);

    public static void OnScp079LockingDoor(Scp079LockingDoorEventArgs ev) => Scp079LockingDoor.InvokeSafely(ev);

    public static void OnScp079InteractingTesla(Scp079InteractingTeslaEventArgs ev) => Scp079InteractingTesla.InvokeSafely(ev);

    public static void OnScp079InteractingElevator(Scp079InteractingElevatorEventArgs ev) => Scp079InteractingElevator.InvokeSafely(ev);

    public static void OnScp079LockingDown(Scp079LockingDownEventArgs ev) => Scp079LockingDown.InvokeSafely(ev);

    public static void OnScp079UsingSpeaker(Scp079UsingSpeakerEventArgs ev) => Scp079UsingSpeaker.InvokeSafely(ev);

    public static void OnScp106CreatingPortal(Scp106CreatingPortalEventArgs ev) => Scp106CreatingPortal.InvokeSafely(ev);

    public static void OnScp106Teleporting(Scp106TeleportingEventArgs ev) => Scp106Teleporting.InvokeSafely(ev);

    public static void OnScp106UsingHuntersAtlas(Scp106UsingHuntersAtlasEventArgs ev) => Scp106UsingHuntersAtlas.InvokeSafely(ev);

    public static void OnScp106Stalking(Scp106StalkingEventArgs ev) => Scp106Stalking.InvokeSafely(ev);

    public static void OnScp096AddingTarget(Scp096AddingTargetEventArgs ev) => Scp096AddingTarget.InvokeSafely(ev);

    public static void OnScp096Charging(Scp096ChargingEventArgs ev) => Scp096Charging.InvokeSafely(ev);

    public static void OnScp096PryingGate(Scp096PryingGateEventArgs ev) => Scp096PryingGate.InvokeSafely(ev);

    public static void OnScp173PlacingTantrum(Scp173PlacingTantrumEventArgs ev) => Scp173PlacingTantrum.InvokeSafely(ev);

    public static void OnScp173UsingBreakneck(Scp173UsingBreakneckEventArgs ev) => Scp173UsingBreakneck.InvokeSafely(ev);

    public static void OnScp173Blinking(Scp173BlinkingEventArgs ev) => Scp173Blinking.InvokeSafely(ev);

    public static void OnScp939PlacingAmnesticCloud(Scp939PlacingAmnesticCloudEventArgs ev) => Scp939PlacingAmnesticCloud.InvokeSafely(ev);

    public static void OnScp939Lunging(Scp939LungingEventArgs ev) => Scp939Lunging.InvokeSafely(ev);

    public static void OnScp049UsingSense(Scp049UsingSenseEventArgs ev) => Scp049UsingSense.InvokeSafely(ev);

    public static void OnScp049UsingCall(Scp049UsingCallEventArgs ev) => Scp049UsingCall.InvokeSafely(ev);
}
