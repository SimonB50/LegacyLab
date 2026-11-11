using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.EventArgs.Scp;
using LegacyLab.API.Features;

namespace LegacyLab.ExamplePlugin;

public partial class ExampleEvents
{
    // Scp049Reviving (all versions). EVENTBLOCK revive keeps the player dead.
    public override void OnScp049Reviving(Scp049RevivingEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-049 {ev.Scp049?.Nickname} is reviving {ev.Target?.Nickname}.");
        if (ExamplePlugin.BlockReviving)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked SCP-049 revive of {ev.Target?.Nickname} (EVENTBLOCK active).");
        }
    }

    // Scp096Enraging (all versions). EVENTBLOCK enrage keeps SCP-096 calm.
    public override void OnScp096Enraging(Scp096EnragingEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-096 {ev.Scp096?.Nickname} is enraging.");
        if (ExamplePlugin.BlockEnraging)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked SCP-096 rage of {ev.Scp096?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnScp096RageEnded(Scp096RageEndedEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-096 {ev.Scp096?.Nickname} calmed down (rage ended).");
    }

    // Scp106Containing (v5-v11). EVENTBLOCK contain blocks the femur breaker.
    public override void OnScp106Containing(Scp106ContainingEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) {ev.Player?.Nickname} pressed the femur breaker (SCP-106 recontainment).");
        if (ExamplePlugin.BlockContaining)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked SCP-106 recontainment by {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    // SCP-079 (v8+). EVENTBLOCK 079exp / 079boost / 079level / 079door / 079lock / 079tesla / 079elevator /
    // 079lockdown / 079speaker.
    public override void OnScp079GainingExperience(Scp079GainingExperienceEventArgs ev)
    {
        if (ExamplePlugin.Boost079Experience)
            ev.Amount *= 10f;

        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-079 {ev.Scp079?.Nickname} is gaining {ev.Amount} experience.");
        if (ExamplePlugin.Block079Experience)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-079 experience (EVENTBLOCK active).");
        }
    }

    public override void OnScp079GainingLevel(Scp079GainingLevelEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-079 {ev.Scp079?.Nickname} is leveling up: {ev.CurrentLevel} -> {ev.NewLevel}.");
        if (ExamplePlugin.Block079Level)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-079 level up (EVENTBLOCK active).");
        }
    }

    public override void OnScp079InteractingDoor(Scp079InteractingDoorEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-079 {ev.Scp079?.Nickname} is toggling door {ev.Door?.Name}.");
        if (ExamplePlugin.Block079Door)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-079 door interaction (EVENTBLOCK active).");
        }
    }

    public override void OnScp079LockingDoor(Scp079LockingDoorEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-079 {ev.Scp079?.Nickname} is locking door {ev.Door?.Name}.");
        if (ExamplePlugin.Block079DoorLock)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-079 door lock (EVENTBLOCK active).");
        }
    }

    public override void OnScp079InteractingTesla(Scp079InteractingTeslaEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-079 {ev.Scp079?.Nickname} is triggering a tesla gate.");
        if (ExamplePlugin.Block079Tesla)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-079 tesla (EVENTBLOCK active).");
        }
    }

    public override void OnScp079InteractingElevator(Scp079InteractingElevatorEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-079 {ev.Scp079?.Nickname} is sending an elevator.");
        if (ExamplePlugin.Block079Elevator)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-079 elevator (EVENTBLOCK active).");
        }
    }

    public override void OnScp079LockingDown(Scp079LockingDownEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-079 {ev.Scp079?.Nickname} is locking down room {ev.Room?.Name}.");
        if (ExamplePlugin.Block079Lockdown)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-079 lockdown (EVENTBLOCK active).");
        }
    }

    public override void OnScp079UsingSpeaker(Scp079UsingSpeakerEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-079 {ev.Scp079?.Nickname} is using the speaker in {ev.Room?.Name}.");
        if (ExamplePlugin.Block079Speaker)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-079 speaker (EVENTBLOCK active).");
        }
    }

    // Remaining SCP abilities. EVENTBLOCK 106portal / 106tp / 106stalk / 096target / 096charge / 096pry / 173tantrum /
    // 173breakneck / 173blink / 939cloud / 939lunge / 049sense / 049call.
    public override void OnScp106CreatingPortal(Scp106CreatingPortalEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) " + $"SCP-106 {ev.Scp106?.Nickname} is creating a portal at ({ev.PositionX:F1}, {ev.PositionY:F1}, {ev.PositionZ:F1}).");
        if (ExamplePlugin.Block106Portal)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-106 portal (EVENTBLOCK active).");
        }
    }

    public override void OnScp106Teleporting(Scp106TeleportingEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) " + $"SCP-106 {ev.Scp106?.Nickname} is teleporting to its portal.");
        if (ExamplePlugin.Block106Teleport)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-106 teleport (EVENTBLOCK active).");
        }
    }

    public override void OnScp106UsingHuntersAtlas(Scp106UsingHuntersAtlasEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) " + $"SCP-106 {ev.Scp106?.Nickname} is using the Hunter's Atlas to {ev.Room?.Name}.");
        if (ExamplePlugin.Block106Teleport)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-106 Hunter's Atlas (EVENTBLOCK active).");
        }
    }

    public override void OnScp106Stalking(Scp106StalkingEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) " + $"SCP-106 {ev.Scp106?.Nickname} is starting to stalk.");
        if (ExamplePlugin.Block106Stalk)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-106 stalk (EVENTBLOCK active).");
        }
    }

    public override void OnScp096AddingTarget(Scp096AddingTargetEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) " + $"SCP-096 {ev.Scp096?.Nickname} is adding target {ev.Target?.Nickname}.");
        if (ExamplePlugin.Block096Target)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-096 target (EVENTBLOCK active).");
        }
    }

    public override void OnScp096Charging(Scp096ChargingEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) " + $"SCP-096 {ev.Scp096?.Nickname} is charging.");
        if (ExamplePlugin.Block096Charge)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-096 charge (EVENTBLOCK active).");
        }
    }

    public override void OnScp096PryingGate(Scp096PryingGateEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) " + $"SCP-096 {ev.Scp096?.Nickname} is prying gate {ev.Gate?.Name}.");
        if (ExamplePlugin.Block096Pry)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-096 gate prying (EVENTBLOCK active).");
        }
    }

    public override void OnScp173PlacingTantrum(Scp173PlacingTantrumEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) " + $"SCP-173 {ev.Scp173?.Nickname} is placing a tantrum.");
        if (ExamplePlugin.Block173Tantrum)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-173 tantrum (EVENTBLOCK active).");
        }
    }

    public override void OnScp173UsingBreakneck(Scp173UsingBreakneckEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) " + $"SCP-173 {ev.Scp173?.Nickname} is activating Breakneck Speeds.");
        if (ExamplePlugin.Block173Breakneck)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-173 breakneck (EVENTBLOCK active).");
        }
    }

    public override void OnScp173Blinking(Scp173BlinkingEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) " + $"SCP-173 {ev.Scp173?.Nickname} is blinking to ({ev.PositionX:F1}, {ev.PositionY:F1}, {ev.PositionZ:F1}).");
        if (ExamplePlugin.Block173Blink)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-173 blink (EVENTBLOCK active).");
        }
    }

    public override void OnScp939PlacingAmnesticCloud(Scp939PlacingAmnesticCloudEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) " + $"SCP-939 {ev.Scp939?.Nickname} is creating an amnestic cloud.");
        if (ExamplePlugin.Block939Cloud)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-939 amnestic cloud (EVENTBLOCK active).");
        }
    }

    public override void OnScp939Lunging(Scp939LungingEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) " + $"SCP-939 {ev.Scp939?.Nickname} is lunging at {ev.Target?.Nickname ?? "nobody"}.");
        if (ExamplePlugin.Block939Lunge)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-939 lunge (EVENTBLOCK active).");
        }
    }

    public override void OnScp049UsingSense(Scp049UsingSenseEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) " + $"SCP-049 {ev.Scp049?.Nickname} is sensing {ev.Target?.Nickname}.");
        if (ExamplePlugin.Block049Sense)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-049 sense (EVENTBLOCK active).");
        }
    }

    public override void OnScp049UsingCall(Scp049UsingCallEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) " + $"SCP-049 {ev.Scp049?.Nickname} is using Call.");
        if (ExamplePlugin.Block049Call)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-049 call (EVENTBLOCK active).");
        }
    }

    // EnteringPocketDimension (all versions). EVENTBLOCK pocket blocks SCP-106's attack.
    public override void OnEnteringPocketDimension(PlayerEnteringPocketDimensionEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-106 {ev.Scp106?.Nickname} is sending {ev.Player?.Nickname} to the pocket dimension.");
        if (ExamplePlugin.BlockPocketEntering)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked SCP-106 attack on {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    // EscapingPocketDimension / FailingEscapePocketDimension (v6+). EVENTBLOCK pdescape / pddeath.
    public override void OnEscapingPocketDimension(PlayerEscapingPocketDimensionEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) {ev.Player?.Nickname} is escaping the pocket dimension.");
        if (ExamplePlugin.BlockPocketEscaping)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Kept {ev.Player?.Nickname} in the pocket dimension (EVENTBLOCK active).");
        }
    }

    public override void OnFailingEscapePocketDimension(PlayerFailingEscapePocketDimensionEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) {ev.Player?.Nickname} took a wrong pocket dimension exit.");
        if (ExamplePlugin.BlockPocketDeath)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Saved {ev.Player?.Nickname} from the pocket dimension (EVENTBLOCK active).");
        }
    }
}
