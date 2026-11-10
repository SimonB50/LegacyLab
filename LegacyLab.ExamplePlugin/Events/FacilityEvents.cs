using System;
using System.Collections.Generic;

using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Decontamination;
using LegacyLab.API.Events.EventArgs.Intercom;
using LegacyLab.API.Events.EventArgs.Map;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.EventArgs.Round;
using LegacyLab.API.Events.EventArgs.Scp914;
using LegacyLab.API.Events.EventArgs.Server;
using LegacyLab.API.Events.EventArgs.Warhead;
using LegacyLab.API.Features;

namespace LegacyLab.ExamplePlugin;

public partial class ExampleEvents
{
    public override void OnInteractingDoor(InteractingDoorEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} is interacting with door '{ev.Door?.Name}' (CanOpen: {ev.CanOpen}).");
    }

    public override void OnInteractedDoor(InteractedDoorEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} interacted with door '{ev.Door?.Name}' (IsOpen: {ev.IsOpen}).");
    }

    public override void OnInteractingElevator(InteractingElevatorEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} is interacting with elevator '{ev.Elevator?.Name}' (Status: {ev.Elevator?.Status}).");

        if (ExamplePlugin.BlockElevator)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked elevator interaction for {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnInteractedElevator(InteractedElevatorEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} interacted with elevator '{ev.Elevator?.Name}'.");
    }

    public override void OnTriggeringTesla(TriggeringTeslaEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (Team: {ev.Player?.Team}) is triggering TeslaGate at ({ev.TeslaGate?.PositionX:0.0}, {ev.TeslaGate?.PositionY:0.0}, {ev.TeslaGate?.PositionZ:0.0}).");

        if (ExamplePlugin.BlockTesla)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked TeslaGate trigger for {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnStartingWarhead(StartingWarheadEventArgs ev)
    {
        string starter = ev.Player != null ? $"{ev.Player.Nickname} (ID: {ev.Player.Id})" : (ev.IsAuto ? "Automatic" : "Server/RA");
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Warhead countdown is starting. Initiator: {starter}.");
    }

    public override void OnStartedWarhead(StartedWarheadEventArgs ev)
    {
        string starter = ev.Player != null ? $"{ev.Player.Nickname} (ID: {ev.Player.Id})" : (ev.IsAuto ? "Automatic" : "Server/RA");
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Warhead countdown started. Initiator: {starter}.");
    }

    public override void OnStoppingWarhead(StoppingWarheadEventArgs ev)
    {
        string stopper = ev.Player != null ? $"{ev.Player.Nickname} (ID: {ev.Player.Id})" : "Server/RA";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Warhead countdown is being stopped by: {stopper}.");
    }

    public override void OnStoppedWarhead(StoppedWarheadEventArgs ev)
    {
        string stopper = ev.Player != null ? $"{ev.Player.Nickname} (ID: {ev.Player.Id})" : "Server/RA";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Warhead countdown was stopped by: {stopper}.");
    }

    public override void OnDetonatingWarhead(DetonatingWarheadEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) Warhead is detonating!");
    }

    public override void OnDetonatedWarhead(DetonatedWarheadEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) Warhead has detonated!");
    }

    public override void OnChangingWarheadLever(ChangingWarheadLeverEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} is toggling Warhead lever: {ev.CurrentState} -> {ev.NewState}.");
    }

    public override void OnChangingWarheadButton(ChangingWarheadButtonEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} is toggling Warhead button/keycard: {ev.CurrentState} -> {ev.NewState}.");
    }

    public override void OnIntercomSpeaking(IntercomSpeakingEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) is speaking on the Intercom.");
    }

    public override void OnIntercomSpeechEnded(IntercomSpeechEndedEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) finished speaking on the Intercom.");
    }

    public override void OnDecontaminating(DecontaminatingEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) LCZ Decontamination is starting...");
    }

    public override void OnDecontaminated(DecontaminatedEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) LCZ Decontamination has begun!");
    }

    public override void OnDecontaminationAnnouncing(DecontaminationAnnouncingEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) LCZ Decontamination announcement (Phase: {ev.Phase}, IsGlobal: {ev.IsGlobal}).");
    }

    public override void OnActivatingScp914(ActivatingScp914EventArgs ev)
    {
        string activator = ev.Player != null ? $"{ev.Player.Nickname} (ID: {ev.Player.Id})" : "Server/RA";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-914 is being activated by {activator} on setting {ev.KnobSetting}.");

        if (ExamplePlugin.BlockScp914)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked SCP-914 activation by {activator} (EVENTBLOCK active).");
        }
    }

    public override void OnActivatedScp914(ActivatedScp914EventArgs ev)
    {
        string activator = ev.Player != null ? $"{ev.Player.Nickname} (ID: {ev.Player.Id})" : "Server/RA";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-914 activated by {activator} on setting {ev.KnobSetting}!");
    }

    public override void OnChangingKnobSetting(ChangingKnobSettingEventArgs ev)
    {
        string changer = ev.Player != null ? $"{ev.Player.Nickname} (ID: {ev.Player.Id})" : "Server/RA";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-914 knob is changing ({changer}): {ev.OldKnobSetting} -> {ev.KnobSetting}.");

        if (ExamplePlugin.BlockScp914)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked SCP-914 knob change by {changer} (EVENTBLOCK active).");
        }
    }

    public override void OnChangedKnobSetting(ChangedKnobSettingEventArgs ev)
    {
        string changer = ev.Player != null ? $"{ev.Player.Nickname} (ID: {ev.Player.Id})" : "Server/RA";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) SCP-914 knob changed ({changer}): {ev.OldKnobSetting} -> {ev.KnobSetting}.");
    }

    public override void OnUpgradingScp914(UpgradingScp914EventArgs ev)
    {
        ConsoleLogger.Info(
            $"[ExamplePlugin] (EventModule) SCP-914 is upgrading intake batch: " +
            $"Players={ev.Players?.Count ?? 0}, Pickups={ev.Pickups?.Count ?? 0}, Knob={ev.KnobSetting}, Mode={ev.Mode}.");

        if (ExamplePlugin.BlockScp914)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked SCP-914 batch upgrade (EVENTBLOCK active).");
        }
    }

    public override void OnUpgradingPickup(UpgradingPickupEventArgs ev)
    {
        ConsoleLogger.Info(
            $"[ExamplePlugin] (EventModule) SCP-914 upgrading pickup #{ev.Pickup?.Serial}: " +
            $"{ev.Pickup?.Type} -> {ev.OutputItemType} (Knob: {ev.KnobSetting}).");
    }

    public override void OnUpgradingPlayer(UpgradingPlayerEventArgs ev)
    {
        ConsoleLogger.Info(
            $"[ExamplePlugin] (EventModule) SCP-914 processing player {ev.Player?.Nickname} (ID: {ev.Player?.Id}): " +
            $"UpgradeItems={ev.UpgradeItems}, HeldOnly={ev.HeldOnly}, Knob={ev.KnobSetting}.");
    }

    public override void OnUpgradingInventoryItem(UpgradingInventoryItemEventArgs ev)
    {
        ConsoleLogger.Info(
            $"[ExamplePlugin] (EventModule) SCP-914 upgrading inventory item of {ev.Player?.Nickname}: " +
            $"{ev.Item?.Type} -> {ev.OutputItemType} (Knob: {ev.KnobSetting}).");
    }

    // ExplodingGrenade (all versions). EVENTBLOCK grenade cancels it (see docs/Events.md for what that stops per version).
    public override void OnExplodingGrenade(ExplodingGrenadeEventArgs ev)
    {
        string thrower = ev.Thrower != null ? $"{ev.Thrower.Nickname} (ID: {ev.Thrower.Id})" : $"unknown player ({ev.ThrowerRole})";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) {ev.Type} grenade of {thrower} exploding at ({ev.PositionX:0.0}, {ev.PositionY:0.0}, {ev.PositionZ:0.0}).");
        if (ExamplePlugin.BlockGrenades)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn("[ExamplePlugin] Blocked grenade explosion (EVENTBLOCK active).");
        }
    }

    // InteractingLocker (all versions). EVENTBLOCK locker blocks it.
    public override void OnInteractingLocker(PlayerInteractingLockerEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) {ev.Player?.Nickname} is using a locker (chamber {ev.Chamber}) at ({ev.PositionX:0.0}, {ev.PositionY:0.0}, {ev.PositionZ:0.0}).");
        if (ExamplePlugin.BlockLockers)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked locker use by {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    // InteractingGenerator / GeneratorActivated (v8+). EVENTBLOCK generator blocks interactions.
    public override void OnInteractingGenerator(PlayerInteractingGeneratorEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) {ev.Player?.Nickname} generator action: {ev.Action} at ({ev.PositionX:0.0}, {ev.PositionY:0.0}, {ev.PositionZ:0.0}).");
        if (ExamplePlugin.BlockGenerators)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked generator {ev.Action} by {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnGeneratorActivated(GeneratorActivatedEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Generator at ({ev.PositionX:0.0}, {ev.PositionY:0.0}, {ev.PositionZ:0.0}) finished activating.");
    }
}
