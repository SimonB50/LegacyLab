using System;
using System.Collections.Generic;

using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Decontamination;
using LegacyLab.API.Events.EventArgs.Intercom;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.EventArgs.Round;
using LegacyLab.API.Events.EventArgs.Scp914;
using LegacyLab.API.Events.EventArgs.Warhead;
using LegacyLab.API.Features;

namespace LegacyLab.ExamplePlugin;

public class ExampleEvents : EventModule
{
    private static readonly Dictionary<int, int> SpinbotStreakByPlayerId = new();

    public override void OnWaitingForPlayers()
    {
        SpinbotStreakByPlayerId.Clear();
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) Waiting for players...");
    }

    public override void OnPlayerJoined(PlayerJoinedEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player joined: {ev.Player?.Nickname} (ID: {ev.Player?.Id})");
    }

    public override void OnPlayerLeft(PlayerLeftEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player left: {ev.Player?.Nickname} (ID: {ev.Player?.Id})");
    }

    public override void OnPlayerBanning(PlayerBanningEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) is being banned for {ev.Duration} minute(s).");

        if (ExamplePlugin.BlockBanning)
        {
            ev.IsAllowed = false;
            ev.Response = "Banning is blocked by ExamplePlugin (EVENTBLOCK ban).";
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked ban of {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnPlayerBanned(PlayerBannedEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} has been banned for {ev.Duration} minute(s).");
    }

    public override void OnPlayerDroppingItem(PlayerDroppingItemEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} is dropping item: {ev.ItemType} (#{ev.Item?.Serial}).");
        if (ExamplePlugin.BlockDropping)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked dropping item {ev.ItemType} for {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnPlayerPickingUpItem(PlayerPickingUpItemEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} is picking up item: {ev.ItemType} (#{ev.Pickup?.Serial}).");
        if (ExamplePlugin.BlockPickingUp)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked picking up item {ev.ItemType} for {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnPlayerChangingItem(PlayerChangingItemEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} is changing item in hand: {ev.OldItemType} -> {ev.NewItemType}.");
    }

    public override void OnPlayerShooting(PlayerShootingEventArgs ev)
    {
        string targetInfo = ev.Target != null ? $"{ev.Target.Nickname} (ID: {ev.Target.Id})" : "environment/wall";
        ConsoleLogger.Info(
            $"[ExamplePlugin] (EventModule) Player {ev.Shooter?.Nickname} is shooting {ev.WeaponType} at {targetInfo} " +
            $"[Dist={ev.Distance:0.0}m, Angle={ev.AngleToTarget:0.0}deg, PosDesync={ev.ClaimedPositionDesync:0.00}m, Hitbox='{ev.Hitbox}'].");

        if (ExamplePlugin.AntiCheatTelemetryEnabled && ev.Shooter != null)
        {
            if (ev.Target != null && ev.Distance > 2.5f && ev.AngleToTarget > 35f)
            {
                ConsoleLogger.Warn(
                    $"[AntiCheat-Telemetry] Suspicious SilentAim / FOV violation by {ev.Shooter.Nickname} (ID: {ev.Shooter.Id}): " +
                    $"Hit {ev.Target.Nickname} at {ev.AngleToTarget:0.0}deg off-crosshair (Dist: {ev.Distance:0.0}m)!");
            }

            if (ev.ClaimedPositionDesync > 4.5f)
            {
                ConsoleLogger.Warn(
                    $"[AntiCheat-Telemetry] Suspicious Shot Position Spoof / Backtrack by {ev.Shooter.Nickname} (ID: {ev.Shooter.Id}): " +
                    $"Claimed source pos is {ev.ClaimedPositionDesync:0.00}m away from server pos!");
            }
        }

        if (ExamplePlugin.BlockShooting)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked shooting for {ev.Shooter?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnPlayerReloadingWeapon(PlayerReloadingWeaponEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} is reloading weapon: {ev.WeaponType}.");

        if (ExamplePlugin.BlockReloading)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked reload for {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnPlayerUsingItem(PlayerUsingItemEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} started using item: {ev.ItemType}.");

        if (ExamplePlugin.BlockUsing)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked using item for {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnPlayerUsedItem(PlayerUsedItemEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} finished using item: {ev.ItemType}.");
    }

    public override void OnPlayerCancelledUsingItem(PlayerCancelledUsingItemEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} cancelled using item: {ev.ItemType}.");
    }

    public override void OnPlayerThrowingItem(PlayerThrowingItemEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} is throwing item: {ev.ItemType} (FullForce: {ev.IsFullForce}).");

        if (ExamplePlugin.BlockThrowing)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked throw for {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnPlayerThrownItem(PlayerThrownItemEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} has thrown item: {ev.ItemType}.");
    }

    public override void OnPlayerCancelledThrowingItem(PlayerCancelledThrowingItemEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} cancelled throwing item: {ev.ItemType}.");
    }

    public override void OnPlayerMuting(PlayerMutingEventArgs ev)
    {
        string typeStr = ev.IsIntercom ? "INTERCOM" : "VOICE";
        string issuerStr = ev.Issuer != null ? $"{ev.Issuer.Nickname} (ID: {ev.Issuer.Id})" : "Server";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) is being {typeStr} MUTED by {issuerStr}.");

        if (ExamplePlugin.BlockMuting)
        {
            ev.IsAllowed = false;
            ev.Response = "Muting is blocked by ExamplePlugin (EVENTBLOCK active)!";
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked {typeStr} MUTE for {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnPlayerMuted(PlayerMutedEventArgs ev)
    {
        string typeStr = ev.IsIntercom ? "INTERCOM" : "VOICE";
        string issuerStr = ev.Issuer != null ? $"{ev.Issuer.Nickname} (ID: {ev.Issuer.Id})" : "Server";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) was {typeStr} MUTED by {issuerStr}.");
    }

    public override void OnPlayerUnmuting(PlayerUnmutingEventArgs ev)
    {
        string typeStr = ev.IsIntercom ? "INTERCOM" : "VOICE";
        string issuerStr = ev.Issuer != null ? $"{ev.Issuer.Nickname} (ID: {ev.Issuer.Id})" : "Server";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) is being {typeStr} UNMUTED by {issuerStr}.");

        if (ExamplePlugin.BlockMuting)
        {
            ev.IsAllowed = false;
            ev.Response = "Unmuting is blocked by ExamplePlugin (EVENTBLOCK active)!";
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked {typeStr} UNMUTE for {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnPlayerUnmuted(PlayerUnmutedEventArgs ev)
    {
        string typeStr = ev.IsIntercom ? "INTERCOM" : "VOICE";
        string issuerStr = ev.Issuer != null ? $"{ev.Issuer.Nickname} (ID: {ev.Issuer.Id})" : "Server";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) was {typeStr} UNMUTED by {issuerStr}.");
    }

    public override void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        string attackerStr = ev.Attacker != null ? $"{ev.Attacker.Nickname} (ID: {ev.Attacker.Id})" : "Environment/Server";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) is taking {ev.Amount:0.#} damage ({ev.DamageType}) from {attackerStr}.");

        if (ExamplePlugin.BlockHurting)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked {ev.Amount:0.#} damage for {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnPlayerHurt(PlayerHurtEventArgs ev)
    {
        string attackerStr = ev.Attacker != null ? $"{ev.Attacker.Nickname} (ID: {ev.Attacker.Id})" : "Environment/Server";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) took {ev.Amount:0.#} damage ({ev.DamageType}) from {attackerStr}.");
    }

    public override void OnPlayerDying(PlayerDyingEventArgs ev)
    {
        string attackerStr = ev.Attacker != null ? $"{ev.Attacker.Nickname} (ID: {ev.Attacker.Id})" : "Environment/Server";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) is dying ({ev.DamageType}) killed by {attackerStr}.");

        if (ExamplePlugin.BlockDying)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked death for {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnPlayerDied(PlayerDiedEventArgs ev)
    {
        string attackerStr = ev.Attacker != null ? $"{ev.Attacker.Nickname} (ID: {ev.Attacker.Id})" : "Environment/Server";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) died ({ev.DamageType}) killed by {attackerStr}.");
    }

    public override void OnPlayerChangingRole(PlayerChangingRoleEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) is changing role: {ev.OldRole} -> {ev.NewRole} (Escape: {ev.IsEscaped}, Lite: {ev.IsLite}).");

        if (ExamplePlugin.BlockRoleChange)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked role change ({ev.OldRole} -> {ev.NewRole}) for {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnPlayerChangedRole(PlayerChangedRoleEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) changed role: {ev.OldRole} -> {ev.NewRole} (Escape: {ev.IsEscaped}, Lite: {ev.IsLite}).");
    }

    public override void OnPlayerEscaping(PlayerEscapingEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) is escaping: {ev.OldRole} -> {ev.NewRole}.");

        if (ExamplePlugin.BlockEscaping)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked escape for {ev.Player?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnPlayerEscaped(PlayerEscapedEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) escaped: {ev.OldRole} -> {ev.NewRole}!");
    }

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

    public override void OnRoundStarting(RoundStartingEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) Round is starting...");
    }

    public override void OnRoundStarted(RoundStartedEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) Round has started!");
    }

    public override void OnRoundEnding(RoundEndingEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Round is ending! Winning team: {ev.LeadingTeam}.");
    }

    public override void OnRoundEnded(RoundEndedEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Round has ended! Winning team: {ev.LeadingTeam}, Duration: {ev.Duration.Minutes:D2}:{ev.Duration.Seconds:D2}.");
    }

    public override void OnRestartingRound(RestartingRoundEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) Round is restarting...");
    }

    public override void OnRespawningTeam(RespawningTeamEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Team is respawning: {ev.Team}.");

        if (ExamplePlugin.BlockRespawn)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked team respawn ({ev.Team}) (EVENTBLOCK active).");
        }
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

    public override void OnSyncingPosition(SyncingPositionEventArgs ev)
    {
        if (!ExamplePlugin.AntiCheatTelemetryEnabled || ev.Player == null || !ev.Player.IsAlive)
            return;

        if (Math.Abs(ev.Pitch) > 89.5f)
        {
            ConsoleLogger.Warn(
                $"[AntiCheat-Telemetry] Illegal Pitch / Anti-Aim detected on {ev.Player.Nickname} (ID: {ev.Player.Id}): Pitch={ev.Pitch:0.0}deg!");
        }

        int playerId = ev.Player.Id;
        if (ev.DeltaYaw > 120f && ev.HorizontalDistance > 0.01f)
        {
            SpinbotStreakByPlayerId.TryGetValue(playerId, out int streak);
            streak++;
            SpinbotStreakByPlayerId[playerId] = streak;

            if (streak >= 12 && streak % 12 == 0)
            {
                ConsoleLogger.Warn(
                    $"[AntiCheat-Telemetry] Suspicious Spinbot / High Angular Velocity on {ev.Player.Nickname} (ID: {playerId}): " +
                    $"DeltaYaw={ev.DeltaYaw:0.0}deg/tick for {streak} consecutive movement ticks!");
            }
        }
        else if (ev.DeltaYaw < 45f && SpinbotStreakByPlayerId.ContainsKey(playerId))
        {
            SpinbotStreakByPlayerId[playerId] = 0;
        }
    }
}
