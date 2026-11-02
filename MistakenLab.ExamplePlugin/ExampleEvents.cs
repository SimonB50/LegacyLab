using MistakenLab.API.Events;
using MistakenLab.API.Events.EventArgs.Player;
using MistakenLab.API.Features;

namespace MistakenLab.ExamplePlugin;

public class ExampleEvents : EventModule
{
    public override void OnWaitingForPlayers()
    {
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

        ev.IsAllowed = false;
        ev.Response = "Not Skibidi!";
        ConsoleLogger.Warn($"[ExamplePlugin] Ban cancelled: {ev.Player?.Nickname} is not so skibidi!.");
    }

    public override void OnPlayerBanned(PlayerBannedEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} has been banned for {ev.Duration} minute(s).");
    }

    public override void OnPlayerDroppingItem(PlayerDroppingItemEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} is dropping item: {ev.ItemType} (#{ev.Item?.Serial}).");
    }

    public override void OnPlayerPickingUpItem(PlayerPickingUpItemEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} is picking up item: {ev.ItemType} (#{ev.Pickup?.Serial}).");
    }

    public override void OnPlayerChangingItem(PlayerChangingItemEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Player?.Nickname} is changing item in hand: {ev.OldItemType} -> {ev.NewItemType}.");
    }

    public override void OnPlayerShooting(PlayerShootingEventArgs ev)
    {
        string targetInfo = ev.Target != null ? $"{ev.Target.Nickname} (ID: {ev.Target.Id})" : "environment/wall";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player {ev.Shooter?.Nickname} is shooting {ev.WeaponType} at {targetInfo}.");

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
}
