using System;
using System.Collections.Generic;

using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Decontamination;
using LegacyLab.API.Events.EventArgs.Intercom;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.EventArgs.Round;
using LegacyLab.API.Events.EventArgs.Scp914;
using LegacyLab.API.Events.EventArgs.Server;
using LegacyLab.API.Events.EventArgs.Warhead;
using LegacyLab.API.Features;

namespace LegacyLab.ExamplePlugin;

public partial class ExampleEvents
{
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

    // PlayerSpawning (v6+): logs every spawn and applies the SPAWNPOS command position.
    public override void OnPlayerSpawning(PlayerSpawningEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) is spawning as {ev.Role} at ({ev.PositionX:0.0}, {ev.PositionY:0.0}, {ev.PositionZ:0.0}).");

        float[] forced = ExamplePlugin.ForcedSpawnPosition;
        if (forced != null)
        {
            ev.PositionX = forced[0];
            ev.PositionY = forced[1];
            ev.PositionZ = forced[2];
            ConsoleLogger.Warn($"[ExamplePlugin] Moved spawn of {ev.Player?.Nickname} to ({forced[0]:0.0}, {forced[1]:0.0}, {forced[2]:0.0}) (SPAWNPOS active).");
        }
    }

    // PlayerChangedSpectatedPlayer (v11+): logs the switch and tells the spectator in their game console. See also SPECTATORS.
    public override void OnPlayerChangedSpectatedPlayer(PlayerChangedSpectatedPlayerEventArgs ev)
    {
        string oldTarget = ev.OldTarget != null ? ev.OldTarget.Nickname : "nobody";
        string newTarget = ev.NewTarget != null ? ev.NewTarget.Nickname : "nobody";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Spectator {ev.Player?.Nickname} (ID: {ev.Player?.Id}) switched: {oldTarget} -> {newTarget}.");
        ev.Player?.SendConsoleMessage($"[ExamplePlugin] You are now watching {newTarget} (was {oldTarget}).", "yellow");
    }

    // Handcuff events (all versions). EVENTBLOCK cuff / uncuff blocks them; CUFFS lists the current state.
    public override void OnPlayerHandcuffing(PlayerHandcuffingEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) {ev.Cuffer?.Nickname ?? "unknown"} is handcuffing {ev.Target?.Nickname} (ID: {ev.Target?.Id}).");
        if (ExamplePlugin.BlockCuffing)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked handcuffing of {ev.Target?.Nickname} (EVENTBLOCK active).");
        }
    }

    public override void OnPlayerUncuffing(PlayerUncuffingEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) {ev.Target?.Nickname} (ID: {ev.Target?.Id}) is being released (cuffer: {ev.Cuffer?.Nickname ?? "gone"}, automatic: {ev.IsAutomatic}).");
        if (ExamplePlugin.BlockUncuffing && !ev.IsAutomatic)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked releasing {ev.Target?.Nickname} (EVENTBLOCK active).");
        }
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
