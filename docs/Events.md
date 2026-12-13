# Events Reference

LegacyLab features a unified, cross-version event system covering **10 major SCP: Secret Laboratory versions (`v5` through `v14`)**. This document provides a complete reference for every event, its supported versions, EventArgs properties, writable parameters, and version-specific considerations.

For in-game verification steps, testing commands, and verification matrices, see [In-Game Testing](Testing.md).

---

## Table of Contents

- [How Events Work](#how-events-work)
  - [Subscribing via EventModule](#subscribing-via-eventmodule-recommended)
  - [Subscribing via Static Delegates](#subscribing-via-static-delegates)
  - [Handler Binding Rules](#handler-binding-rules-for-registerhandler)
  - [Exception Handling & Fault Isolation](#exception-handling--fault-isolation)
  - [Conventions](#conventions)
- [Reading the Tables](#reading-the-tables)
- [ServerEvents](#serverevents)
- [RoundEvents](#roundevents)
- [PlayerEvents](#playerevents)
  - [Connection, Moderation & Commands](#connection-moderation--commands)
  - [Role, Spawning & Spectating](#role-spawning--spectating)
  - [Health & Combat](#health--combat)
  - [Inventory & Items](#inventory--items)
  - [Map Interaction](#map-interaction)
  - [Network Hooks (Advanced)](#network-hooks-advanced)
- [WarheadEvents](#warheadevents)
- [DecontaminationEvents](#decontaminationevents)
- [IntercomEvents](#intercomevents)
- [Scp914Events](#scp914events)
- [MapEvents](#mapevents)
- [ScpEvents](#scpevents)
- [Player Wrapper State Used by Events](#player-wrapper-state-used-by-events)
- [Adding a New Event (Contributors)](#adding-a-new-event-contributors)

---

## How Events Work

### Subscribing via `EventModule` (Recommended)

Inherit from `EventModule` and override the desired virtual methods. Any non-abstract `EventModule` subclass defined inside your plugin assembly is automatically discovered, instantiated, and registered when `Plugin.AutoRegisterModules` is `true` (the default). It is automatically unregistered when your plugin is disabled.

```csharp
using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Player;

namespace MyPlugin;

public class MyPlayerEvents : EventModule
{
    public override void OnPlayerHandcuffing(PlayerHandcuffingEventArgs ev)
    {
        // Prevent handcuffing SCPs
        if (ev.Target.IsScp)
        {
            ev.IsAllowed = false;
        }
    }
}
```

> [!TIP]
> A module can be split across multiple files using C# `partial class` definitions (for example, grouping player, server, and facility handlers separately, as seen in `LegacyLab.ExamplePlugin/Events/`).

### Subscribing via Static Delegates

Every category is exposed as a static class containing standard C# events (`ServerEvents`, `RoundEvents`, `PlayerEvents`, `WarheadEvents`, `DecontaminationEvents`, `IntercomEvents`, `Scp914Events`, `MapEvents`, `ScpEvents`). You can subscribe to them directly:

```csharp
using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Player;

PlayerEvents.PlayerSpawning += OnPlayerSpawning;

private void OnPlayerSpawning(PlayerSpawningEventArgs ev)
{
    // Custom spawn logic
}
```

### Handler Binding Rules for `RegisterHandler`

Arbitrary classes can be registered dynamically via `EventManager.RegisterHandler(objectInstance)`.

A public method named `On{X}` on the object is automatically bound to event `E` in `{Category}Events` when:
1. The method parameters match the event signature.
2. `X` matches `E`, `{Category}{E}`, or contains `{Category}` within the name (e.g. `OnChangingWarheadLever` binds to `WarheadEvents.ChangingLever`).
3. Each method binds to at most one event.

### Exception Handling & Fault Isolation

Event handlers execute sequentially in a safe wrapper. If a handler throws an unhandled exception:
- The error is caught and logged to the server console with the offending plugin's name.
- Subsequent handlers still execute normally.
- The underlying game method is not interrupted.

```text
[MyPlugin] [ERROR] Handler MyPlugin.MyEvents.OnPlayerHurting threw while handling event 'PlayerHurting':
System.NullReferenceException: Object reference not set to an instance of an object...
```

### Conventions

| Convention | Description |
| :--- | :--- |
| `IsAllowed` | Set to `false` to cancel the action. Only present on events whose underlying game mechanics support cancellation. |
| `Response` | A string sent back to the sender when an action is cancelled (e.g. for commands, bans, or mutes). |
| `IsSuccess` | Controls whether `Response` displays as green (success) or red (error) in the client console or Remote Admin panel. |
| `Position` & `PositionX/Y/Z` | Since plugins might not reference `UnityEngine`, 3D coordinates are exposed both as `Vector3` and as three discrete `float` values (`PositionX`, `PositionY`, `PositionZ`). |
| `-ing` vs. `-ed` Pairs | Methods ending in `-ing` execute **before** an action occurs (allowing inspection, modification, or cancellation). Methods ending in `-ed` execute **after** the action completes (informational). |

---

## Reading the Tables

- **Versions**: Supported game major versions. `all` signifies support across **v5 through v14**. Version-limited events carry `[SupportedVersions]`, so the same range is available at runtime through `VersionSupport.GetRange(...)`; handling an event the running version never raises logs a one-time warning (see [Version Support](VersionSupport.md)).
- **EventArgs Type**: The strongly typed event arguments class located in `LegacyLab.API.Events.EventArgs.*`.
- **Writable**: Fields and properties that your handler can modify to influence the game outcome.
- **Player Property**: All `PlayerEvents` args contain a `Player` wrapper property by default unless specific actors (`Cuffer`, `Target`, `Attacker`) are noted.

---

## ServerEvents

Static container: `LegacyLab.API.Events.ServerEvents`

| Event | Versions | EventArgs Type | Writable Properties | Notes & Behavior |
| :--- | :---: | :--- | :--- | :--- |
| `WaitingForPlayers` | `all` | — *(no arguments)* | — | Wrapper caches (`Player`, `Door`, `Room`, etc.) are reset immediately before this event fires. Also accessible via `RoundEvents.WaitingForPlayers`; `EventModule.OnWaitingForPlayers` binds once. |
| `RemoteAdminCommandExecuting` | `all` | `RemoteAdminCommandExecutingEventArgs` | `IsAllowed`, `Response`, `IsSuccess` | Triggered for every Remote Admin query (panel or `/cmd` in the server console on `v9+`). `Sender` is `null` if executed from the server console. `Command` is normalized to uppercase. Not raised for silent polling (`REQUEST_DATA ... SILENT`) or internal/admin chat queries (`@...`, `$...`) on `v9+`. |
| `ConsoleCommandExecuting` | `all` | `ConsoleCommandExecutingEventArgs` | `IsAllowed`, `Response` | Triggered when a command is entered into the server console. On `v9+`, commands prefixed with `/` are forwarded to Remote Admin and also trigger `RemoteAdminCommandExecuting`. |
| `BanIssuing` | `all` | `BanIssuingEventArgs` | `IsAllowed`, `Reason`, `ExpiresAt`, `Duration` | Fires before a ban record is written to the game's ban files: Remote Admin bans, offline bans (`oban`, `v10+`), other plugins and `Bans`. One event per record — a player ban writes up to three (user id, second user id, IP), told apart by `Kind` (`UserId`/`Ip`) and `Id`. `Player` is the matching online player, if any. Updating an existing ban raises it once; bans issued from a handler of this event do not raise it again. Cancelling does not stop the game from disconnecting an online player — cancel `PlayerBanning` for that. |
| `BanIssued` | `all` | `BanIssuedEventArgs` | — | Fires after a ban record was written. Contains the `BanEntry`. |
| `BanRevoking` | `all` | `BanRevokingEventArgs` | `IsAllowed` | Fires before a ban is removed (Remote Admin `unban`, other plugins, `Bans.Unban*`). Not raised when the game drops expired bans or replaces a ban that is being updated. `Ban` gives the current entry. |
| `BanRevoked` | `all` | `BanRevokedEventArgs` | — | Fires after a ban that existed has been removed. |

---

## RoundEvents

Static container: `LegacyLab.API.Events.RoundEvents`

| Event | Versions | EventArgs Type | Writable Properties | Notes & Behavior |
| :--- | :---: | :--- | :--- | :--- |
| `WaitingForPlayers` | `all` | — *(no arguments)* | — | Fires when the server enters the lobby waiting state. Identical timing to `ServerEvents.WaitingForPlayers`. |
| `Starting` | `all` | `RoundStartingEventArgs` | — | Fires when the round start sequence begins. |
| `Started` | `all` | `RoundStartedEventArgs` | — | Fires when the round has officially begun and players are spawned. |
| `Ending` | `all` | `RoundEndingEventArgs` | `IsAllowed` | Fires when end-of-round conditions are evaluated. Setting `IsAllowed = false` prevents the round from ending. |
| `Ended` | `all` | `RoundEndedEventArgs` | — | Fires after the round ends. Includes `Duration` (TimeSpan) of the round. |
| `Restarting` | `all` | `RestartingRoundEventArgs` | — | Fires when the round is about to restart and reload the level. |
| `RespawningTeam` | `all` | `RespawningTeamEventArgs` | `Team`, `IsAllowed` | Fires before a reinforcement wave spawns (MTF or Chaos). Handlers can cancel the wave or change the spawning `Team`. |

---

## PlayerEvents

Static container: `LegacyLab.API.Events.PlayerEvents`

### Connection, Moderation & Commands

| Event | Versions | EventArgs Type | Writable Properties | Notes & Behavior |
| :--- | :---: | :--- | :--- | :--- |
| `PlayerJoined` | `all` | `PlayerJoinedEventArgs` | — | Fires when a player has completed authentication and joined the server. |
| `PlayerLeft` | `all` | `PlayerLeftEventArgs` | — | Fires when a player disconnects. The internal `Player` wrapper is destroyed immediately after this event. |
| `PlayerPreAuthenticating` | `v9+` | `PlayerPreAuthenticatingEventArgs` | `IsAllowed`, `RejectionReason`, `BanExpiresAt`, `IsForced` | Fires when a connecting client has passed every check of the game (version, token, bans, whitelist, geoblocking, slots; on `v12+` also the NW plugin API) and is about to be accepted. There is no `Player` yet: `UserId` (`null` with `online_mode: false`), `IpAddress`, `IsAuthenticated`. `Reject(reason)` refuses the connection with a custom message; `RejectBanned(reason, expiresAt)` shows the client's ban screen. |
| `PlayerBanning` | `all` | `PlayerBanningEventArgs` | `IsAllowed`, `Response` | Fires before a player on the server is banned through the game's ban flow. `Duration` is in the version's unit (minutes up to `v9`, seconds from `v10`); `DurationSpan` is a `TimeSpan`. Also `Reason`, `Issuer` (player or `null`) and `IssuerName`. Bans of length 0 are kicks and raise `PlayerKicking` instead. |
| `PlayerBanned` | `all` | `PlayerBannedEventArgs` | — | Fires after the game accepted a player ban. Same data as `PlayerBanning`. |
| `PlayerKicking` | `all` | `PlayerKickingEventArgs` | `IsAllowed`, `Reason` | Fires before a player is kicked: Remote Admin kick / ban of length 0, `Player.Kick`. Up to `v11` the game kicks through `BanUser` with duration 0; from `v12` through `BanPlayer.KickUser`. A changed `Reason` is not applied to kicks from the Remote Admin `BAN` command, which keep the admin's reason. |
| `PlayerKicked` | `all` | `PlayerKickedEventArgs` | — | Fires after a kick. Contains `Reason`, `Issuer`, `IssuerName`. |
| `PlayerGroupChanging` | `v6+` | `PlayerGroupChangingEventArgs` | `IsAllowed`, `NewGroup` | Fires before a player's Remote Admin group changes: on join from the config, Remote Admin `setgroup`, a password login, `RemoteAdminGroups.SetGroup`. `OldGroup`/`NewGroup` may be `null`; `OldGroupName`/`NewGroupName` resolve config keys and names given to `RemoteAdminGroups.Create`. Changes made from a handler do not raise it again. |
| `PlayerGroupChanged` | `v6+` | `PlayerGroupChangedEventArgs` | — | Fires after the group changed. |
| `PlayerCheckingReservedSlot` | `v7+` | `PlayerCheckingReservedSlotEventArgs` | `HasReservedSlot`, `BypassLimit` | Fires when the game checks whether a connecting client may use a reserved slot. `v7`–`v8`: only when the server is full, by `IpAddress`. `v9+`: during pre-authentication, by `UserId`. `BypassLimit` (let in even when the reserved slots are full too) works on `v12+`. Ids given with `ReservedSlots.Grant` already count as `HasReservedSlot`. A reserved slot only opens the extra places set by `reserved_slots` (by default the number of file entries, so 0 with an empty file); raise `ReservedSlots.Capacity` (`v9+`) or the config when granting at runtime. |
| `PlayerReporting` | `v8+` | `PlayerReportingEventArgs` | `IsAllowed`, `Reason`, `Response` | Fires when a player sends a report from the in-game menu, before the game's own checks (rate limit, reason length, verification). `Reporter`, `Target`, `IsCheaterReport` (global moderation; otherwise a report to the server's staff, `v10+`). A refused report is not sent anywhere; `Response` is printed in the reporter's console. |
| `PlayerMuting` | `all` | `PlayerMutingEventArgs` | `IsAllowed`, `Response` | Triggered by Remote Admin `MUTE` or `IMUTE` commands. `v5`–`v6` lack native mute mechanisms; LegacyLab emulates mute behavior on those versions, so there it fires only for `Player.Mute`. |
| `PlayerUnmuting` | `all` | `PlayerUnmutingEventArgs` | `IsAllowed`, `Response` | Triggered by Remote Admin `UNMUTE` or `IUNMUTE` commands. |
| `PlayerMuted` | `all` | `PlayerMutedEventArgs` | — | Fires when a player is muted. Contains `Issuer` and `IsIntercom`. |
| `PlayerUnmuted` | `all` | `PlayerUnmutedEventArgs` | — | Fires when a player is unmuted. Contains `Issuer` and `IsIntercom`. |
| `PlayerConsoleCommandExecuting` | `v8+` | `PlayerConsoleCommandExecutingEventArgs` | `IsAllowed`, `Response`, `IsSuccess` | Triggered when a player enters `.cmd` into their client console. `v5`–`v7` clients do not support client console commands. On `v8`–`v10`, the base game responds with "Command not found.", making this event the primary way to implement custom player commands. |

### Role, Spawning & Spectating

| Event | Versions | EventArgs Type | Writable Properties | Notes & Behavior |
| :--- | :---: | :--- | :--- | :--- |
| `PlayerChangingRole` | `all` | `PlayerChangingRoleEventArgs` | `NewRole`, `IsAllowed` | Fires before a player changes roles. Contains `OldRole`, `IsLite`, and `IsEscaped`. Set `IsAllowed = false` to block the role change. |
| `PlayerChangedRole` | `all` | `PlayerChangedRoleEventArgs` | — | Fires after a player has changed roles. Contains `OldRole`, `NewRole`, `IsLite`, and `IsEscaped`. |
| `PlayerSpawning` | `v6+` | `PlayerSpawningEventArgs` | `Position` (`PositionX/Y/Z`) | Fires after `PlayerChangingRole` when an alive role is placed at a spawnpoint. Does not fire for "lite" role transitions. Modifying `Position` redirects where the player spawns. |
| `PlayerEscaping` | `all` | `PlayerEscapingEventArgs` | `NewRole`, `IsAllowed` | Fires when a Class-D or Scientist reaches the escape zone. Handlers can cancel the escape or alter the destination `NewRole`. |
| `PlayerEscaped` | `all` | `PlayerEscapedEventArgs` | — | Fires after a player successfully escapes. |
| `PlayerChangedSpectatedPlayer` | `v11+` | `PlayerChangedSpectatedPlayerEventArgs` | — | Informational event when a spectator changes target. Contains `OldTarget` and `NewTarget`. |

> [!WARNING]
> **Version Caveats for Spawning & Spectating:**
> - **`PlayerSpawning` on v5:** On `v5`, the client autonomously determines its own spawnpoint, so server-side spawn interception is not available. To position players on `v5`, set `Player.Position` immediately after the role change instead.
> - **`PlayerChangedSpectatedPlayer` on v5–v10:** Clients on `v5`–`v10` do not report their spectator target to the server, so no server-side spectator change event is possible on those versions.

### Health & Combat

| Event | Versions | EventArgs Type | Writable Properties | Notes & Behavior |
| :--- | :---: | :--- | :--- | :--- |
| `PlayerHurting` | `all` | `PlayerHurtingEventArgs` | `Amount`, `IsAllowed` | Fires before damage is inflicted. Contains `Attacker` and `DamageType`. Modifying `Amount` alters incoming damage; setting `IsAllowed = false` negates damage entirely. |
| `PlayerHurt` | `all` | `PlayerHurtEventArgs` | — | Informational event firing after damage has been applied. |
| `PlayerDying` | `all` | `PlayerDyingEventArgs` | `IsAllowed` | Fires before a player dies. Cancelling keeps the player alive. Contains `Attacker` and `DamageType`. |
| `PlayerDied` | `all` | `PlayerDiedEventArgs` | — | Fires after a player has died. |
| `PlayerFlashed` | `v11+` | `PlayerFlashedEventArgs` | `IsAllowed` | Fires for every player a flashbang is about to blind/deafen. Contains `Player` and `Thrower`. Cancelling protects that player only. Not available before `v11`: `v7`–`v9` blind on the client, `v10` in one server loop without a per-player hook (cancel the whole flash with `MapEvents.ExplodingGrenade` there). |
| `PlayerSpawningRagdoll` | `all` | `PlayerSpawningRagdollEventArgs` | `IsAllowed` | Fires before the body of a player who died is spawned. Contains `Player` (`null` if they already left), `Role`, `Position` (`PositionX/Y/Z`, read-only) and `DamageType`. Cancelling leaves no body; round statistics (SCP kills, `v5`–`v9`) are still counted. Without a body SCP-049 cannot revive the player. Only death ragdolls are reported (not e.g. SCP-3114 decoy bodies on `v13+`). |
| `PlayerShooting` | `all` | `PlayerShootingEventArgs` | `IsAllowed` | Contains rich weapon telemetry: `Weapon`, `WeaponType`, `Target`, `SourcePosition`, `TargetPosition`, `Direction`, `Hitbox`, `Distance`, `AngleToTarget`, and position desync offsets (`ClaimedPositionDesync`). Raised **before** the game's own shot validation, so it also fires for shots the game would reject (cooldown, no ammo, invalid positions). |
| `PlayerReloadingWeapon` | `all` | `PlayerReloadingWeaponEventArgs` | `IsAllowed` | Fires when a player begins reloading a weapon. |
| `PlayerHandcuffing` | `all` | `PlayerHandcuffingEventArgs` | `IsAllowed` | Raised only after engine checks (distance, disarmer equipped, valid target team) pass. Contains `Cuffer` and `Target`. On `v5`–`v8`, cancelling also preserves the target's inventory (the base game would otherwise drop it). Admin cuffs without a cuffer (`v10` `ForceCuff`, `v11+` RA `disarm`) are **not** reported. |
| `PlayerUncuffing` | `all` | `PlayerUncuffingEventArgs` | `IsAllowed` | Covers players freed by someone, the RA `release` command (`v10+`, cancellable) and automatic releases (`IsAutomatic`). Contains `Target` and `Cuffer` (`null` if the cuffer already left). |

> [!NOTE]
> **Cancelling `PlayerShooting`:** Cancelling stops everything other players would see or hear (`v5` `RpcSyncAudio`/`RpcSyncAnim`, `v6`–`v10` `RpcConfirmShot`, `v11+` `GunAudioMessage`), the damage, and the ammo use (`v11+` resends the firearm status). The shooter's **own** first-person animation, sound, and recoil can never be cancelled on any version: the client plays them before the shot reaches the server. NW's PluginAPI `PlayerShotWeaponEvent` (`v12+`) runs later (after ammo and sound) and only skips the hit. To keep the shot but skip the damage, cancel `PlayerHurting` instead.
>
> **Automatic Uncuffing on v9+:** When a cuffer dies, drops their disarmer, moves out of range, or the handcuffed player changes role, the game releases the target on its own. Setting `IsAllowed = false` on automatic releases (`IsAutomatic == true`) is ignored because the game engine continuously re-evaluates the condition every tick. `v5`–`v8`: the cuffer's own client releases the target when it loses its disarmer (death, role change, dropped) or the target is over 200 m away; the server reports those as `IsAutomatic` too (a cuffer releasing on purpose with the aim key is manual).

### Inventory & Items

| Event | Versions | EventArgs Type | Writable Properties | Notes & Behavior |
| :--- | :---: | :--- | :--- | :--- |
| `PlayerChangingItem` | `all` | `PlayerChangingItemEventArgs` | `IsAllowed` | Fires when a player switches the active item in hand. Contains `OldItemType`, `NewItemType`, and `NewItem`. |
| `PlayerDroppingItem` | `all` | `PlayerDroppingItemEventArgs` | `IsAllowed` | Fires before an item is dropped from inventory. Contains `Item` and `ItemType`. |
| `PlayerPickingUpItem` | `all` | `PlayerPickingUpItemEventArgs` | `IsAllowed` | Fires when a player attempts to pick up an item from the floor. Contains `Pickup` and `ItemType`. |
| `PlayerUsingItem` | `all` | `PlayerUsingItemEventArgs` | `IsAllowed` | Fires when a player starts consuming or using a usable item (medkit, adrenaline, SCP item). |
| `PlayerUsedItem` | `all` | `PlayerUsedItemEventArgs` | — | Fires after an item has been successfully consumed/used. |
| `PlayerCancelledUsingItem` | `v9+` | `PlayerCancelledUsingItemEventArgs` | — | Fires if item consumption is aborted. Not available on `v5`–`v8` as older clients did not support cancellation. |
| `PlayerUsingCoin` | `v11+` | `PlayerUsingCoinEventArgs` | `IsAllowed`, `IsTails` | Fires when a player flips a coin; the result is already drawn and can be changed. A cancelled flip shows no animation. On `v12+` it runs after NW PluginAPI's `PlayerPreCoinFlip`. Coins cannot be flipped on `v5`–`v10`. |
| `PlayerUsedCoin` | `v11+` | `PlayerUsedCoinEventArgs` | — | Fires after the flip result was sent to the clients (`IsTails`). |
| `PlayerThrowingItem` | `all` | `PlayerThrowingItemEventArgs` | `IsFullForce`, `IsAllowed` | Fires when throwing a grenade or throwable item. Contains `Item`, `Grenade`, and `ItemType`. |
| `PlayerThrownItem` | `all` | `PlayerThrownItemEventArgs` | — | Fires after the throwable object has been released into the game world. |
| `PlayerCancelledThrowingItem` | `v11+` | `PlayerCancelledThrowingItemEventArgs` | — | Fires when a player cancels throwing a grenade. Not supported on `v5`–`v10`. |

### Map Interaction

| Event | Versions | EventArgs Type | Writable Properties | Notes & Behavior |
| :--- | :---: | :--- | :--- | :--- |
| `InteractingDoor` | `all` | `InteractingDoorEventArgs` | `CanOpen`, `IsAllowed` | Fires when a player attempts to open, close, or unlock a door. Modifying `CanOpen` overrides permission checks; setting `IsAllowed = false` suppresses the interaction. |
| `InteractedDoor` | `all` | `InteractedDoorEventArgs` | — | Fires after a door interaction completes. Contains `Door` and resulting `IsOpen` state. |
| `InteractingElevator` | `all` | `InteractingElevatorEventArgs` | `IsAllowed` | Fires when a player presses an elevator call or destination button. Contains `Elevator`. |
| `InteractedElevator` | `all` | `InteractedElevatorEventArgs` | — | Fires after elevator movement has been initiated. |
| `TriggeringTesla` | `all` *(except v6)* | `TriggeringTeslaEventArgs` | `IsAllowed` | Fires when a player approaches a Tesla gate. Setting `IsAllowed = false` prevents the gate from bursting. *(Not available on `v6` due to engine differences).* |
| `InteractingLocker` | `all` | `PlayerInteractingLockerEventArgs` | `IsAllowed` | Fires before a player uses a locker. Contains `Player`, `Chamber` (`-1` on `v5`–`v8`) and `Position` (`PositionX/Y/Z`). `v5`–`v7`: taking the single item out of an old item locker; `v8`: opening an old locker; `v9+`: opening/closing a chamber (weapon lockers, SCP pedestals, ...). Raised after the game's range/cooldown checks. |
| `InteractingGenerator` | `v8+` | `PlayerInteractingGeneratorEventArgs` | `IsAllowed` | Fires before a player uses an SCP-079 generator. Contains `Player`, `Position` and `Action` (`GeneratorAction.Door` = unlock/open/close, `Activate` = insert tablet (`v8`–`v10`) / pull lever (`v11+`), `Deactivate` = eject tablet / lever or cancel button while running). Generators do not exist before `v8`. |
| `EnteringPocketDimension` | `all` | `PlayerEnteringPocketDimensionEventArgs` | `IsAllowed` | Fires when SCP-106 catches a player and is about to send them to the pocket dimension. Contains `Player` and `Scp106`. Raised after the game's range/line-of-sight checks; cancelling stops the whole attack (no damage, no teleport). `v5`–`v11`: not raised while SCP-106 is recontained (the attack kills then). `v13+`: the first hit only applies corrosion; the event fires for the hit that teleports. |
| `EscapingPocketDimension` | `v6+` | `PlayerEscapingPocketDimensionEventArgs` | `IsAllowed` | Fires when a player walks through the pocket dimension exit and is about to be teleported out. Cancelling keeps the player inside. `v5` handles the exits on the client. |
| `FailingEscapePocketDimension` | `v6+` | `PlayerFailingEscapePocketDimensionEventArgs` | `IsAllowed` | Fires when a player walks through a wrong pocket dimension exit and is about to die (also for the right exit when the game kills anyway: SCP-106 recontained on `v6`–`v11`, warhead detonated on `v12+`). Cancelling keeps the player alive inside. |

### Network Hooks (Advanced)

> [!CAUTION]
> Network hook events fire at extremely high frequencies (e.g. every movement tick per connected client). Ensure any handler logic attached to these events is non-blocking, highly optimized, and allocates zero heap memory (`0-alloc`).

| Event | Versions | EventArgs Type | Writable Properties | Notes & Behavior |
| :--- | :---: | :--- | :--- | :--- |
| `TransmittingPosition` | `all` | `TransmittingPositionEventArgs` | `Receiver`, `Position` (`X/Y/Z`), `RotationHorizontal`, `IsInvisible` | Controls the server → client position packet sent to `Receiver`. Allows implementing per-observer client spoofing, fake positions, and player invisibility. The underlying patch skips processing entirely when no handlers are subscribed. |
| `SyncingPosition` | `all` | `SyncingPositionEventArgs` | `NewPosition` (`X/Y/Z`), `Pitch`, `Yaw`, `IsAllowed` | Client → server movement synchronization packet. Includes real-time velocity and rotation telemetry (`Speed`, `DeltaYaw`, etc.). The underlying patch skips processing entirely when no handlers are subscribed. |

---

## WarheadEvents

Static container: `LegacyLab.API.Events.WarheadEvents`

| Event | Versions | EventArgs Type | Writable Properties | Notes & Behavior |
| :--- | :---: | :--- | :--- | :--- |
| `Starting` | `all` | `StartingWarheadEventArgs` | `IsAllowed` | Fires when detonation sequence begins. Contains `Player` (initiator) and `IsAuto` (true for automatic alpha warhead). |
| `Started` | `all` | `StartedWarheadEventArgs` | — | Fires after the countdown siren starts. |
| `Stopping` | `all` | `StoppingWarheadEventArgs` | `IsAllowed` | Fires when a player attempts to cancel the detonation sequence. Contains `Player`. |
| `Stopped` | `all` | `StoppedWarheadEventArgs` | — | Fires after the warhead countdown has been cancelled. |
| `Detonating` | `all` | `DetonatingWarheadEventArgs` | `IsAllowed` | Fires immediately before the nuclear blast triggers. Cancelling aborts the blast. |
| `Detonated` | `all` | `DetonatedWarheadEventArgs` | — | Fires after the facility has detonated. |
| `ChangingLever` | `all` | `ChangingWarheadLeverEventArgs` | `IsAllowed` | Fires when a player flips the arming lever in the Alpha Warhead silo. Contains `CurrentState` and `NewState`. |
| `ChangingButton` | `all` | `ChangingWarheadButtonEventArgs` | `IsAllowed` | Fires when a player interacts with the surface detonation keycard panel cover. Contains `CurrentState` and `NewState`. |

---

## DecontaminationEvents

Static container: `LegacyLab.API.Events.DecontaminationEvents`

| Event | Versions | EventArgs Type | Writable Properties | Notes & Behavior |
| :--- | :---: | :--- | :--- | :--- |
| `Announcing` | `all` | `DecontaminationAnnouncingEventArgs` | `IsAllowed` | Fires before a Light Containment Zone decontamination broadcast plays. Contains `Phase` (countdown stage) and `IsGlobal`. |
| `Decontaminating` | `all` | `DecontaminatingEventArgs` | `IsAllowed` | Fires when the final decontamination sequence begins. Cancelling stops the gas release and door lockdown. |
| `Decontaminated` | `all` | `DecontaminatedEventArgs` | — | Fires after Light Containment Zone has been fully locked down and decontaminated. |

---

## IntercomEvents

Static container: `LegacyLab.API.Events.IntercomEvents`

| Event | Versions | EventArgs Type | Writable Properties | Notes & Behavior |
| :--- | :---: | :--- | :--- | :--- |
| `Speaking` | `all` | `IntercomSpeakingEventArgs` | `IsAllowed` | Fires when a player begins transmitting over the intercom station. Setting `IsAllowed = false` denies access. |
| `SpeechEnded` | `all` | `IntercomSpeechEndedEventArgs` | — | Fires when the transmission finishes or times out. |

---

## Scp914Events

Static container: `LegacyLab.API.Events.Scp914Events`

| Event | Versions | EventArgs Type | Writable Properties | Notes & Behavior |
| :--- | :---: | :--- | :--- | :--- |
| `Activating` | `all` | `ActivatingScp914EventArgs` | `KnobSetting`, `IsAllowed` | Fires when the activation key is turned. Contains `Player` and `KnobSetting`. |
| `Activated` | `all` | `ActivatedScp914EventArgs` | — | Fires when the machine cycle begins. |
| `ChangingKnobSetting` | `all` | `ChangingKnobSettingEventArgs` | `KnobSetting`, `IsAllowed` | Fires when a player turns the dial. Can alter the destination `KnobSetting` or block the turn. |
| `ChangedKnobSetting` | `all` | `ChangedKnobSettingEventArgs` | — | Fires after the dial setting is changed. Contains `OldKnobSetting` and `KnobSetting`. |
| `Upgrading` | `all` | `UpgradingScp914EventArgs` | `MoveVector`, `Mode`, `KnobSetting`, `IsAllowed` | Fires for the bulk upgrade cycle. Contains collections of `Players` and `Pickups` inside the intake chamber. |
| `UpgradingPickup` | `all` | `UpgradingPickupEventArgs` | `OutputPosition`, `KnobSetting`, `IsOutputOverridden`, `IsAllowed` | Fires per item on the floor. Handlers can redirect `OutputPosition` or change the resulting item type. |
| `UpgradingPlayer` | `all` | `UpgradingPlayerEventArgs` | `OutputPosition`, `UpgradeItems`, `HeldOnly`, `KnobSetting`, `IsAllowed` | Fires per player inside the chamber. Controls teleport destination and whether inventory items are upgraded. |
| `UpgradingInventoryItem` | `all` | `UpgradingInventoryItemEventArgs` | `KnobSetting`, `IsOutputOverridden`, `IsAllowed` | Fires for each individual inventory item carried by a player being processed by SCP-914. |

---

## MapEvents

Static container: `LegacyLab.API.Events.MapEvents`

| Event | Versions | EventArgs Type | Writable Properties | Notes & Behavior |
| :--- | :---: | :--- | :--- | :--- |
| `ExplodingGrenade` | `all` | `ExplodingGrenadeEventArgs` | `IsAllowed` | Fires on the server when a frag or flash grenade explodes. Contains `Thrower` (`null` on `v5` or if the thrower left), `ThrowerRole`, `Position` (`PositionX/Y/Z`) and `Type` (`GrenadeType.Frag` / `Flash`). |
| `GeneratorActivated` | `v8+` | `GeneratorActivatedEventArgs` | — | Fires when an SCP-079 generator finishes activating. Contains `Position`. Informational. |

> [!WARNING]
> **What cancelling `ExplodingGrenade` stops depends on the version:**
> - **`v5`–`v6`:** every client simulates the grenade itself; only the **damage** is cancelled. `v5` passes just the thrower's role (`Thrower` is `null`, see `ThrowerRole`). These versions have no flashbang.
> - **`v7`–`v8`:** clients simulate the explosion; damage, destroyed doors/windows and chained grenades are cancelled. Flashes blind on the client and cannot be stopped.
> - **`v9`–`v10`:** the fuse runs on the server; damage, doors, windows, chains and (`v10`) server-side blinding are cancelled, and the grenade object is removed. Whether clients still show the explosion visual depends on client code (verify in game).
> - **`v11`–`v12`:** the server's part of the explosion (damage, doors, blinding) is cancelled; clients still play the visual when the projectile disappears.
> - **`v13+`:** the grenade is removed without exploding at all (no damage, no visual).

---

## ScpEvents

Static container: `LegacyLab.API.Events.ScpEvents`

SCP mechanics were rewritten twice (old `ScpXXXPlayerScript` on `v5`–`v9`, `PlayableScps` on `v10`–`v11`, `PlayerRoles` abilities on `v12+`); these events give the same meaning on every version where the mechanic exists. SCP attacks themselves are covered by `PlayerHurting` / `PlayerDying` with the SCP's `DamageType`; SCP-106's pocket dimension attack by `PlayerEvents.EnteringPocketDimension`.

| Event | Versions | EventArgs Type | Writable Properties | Notes & Behavior |
| :--- | :---: | :--- | :--- | :--- |
| `Scp049Reviving` | `all` | `Scp049RevivingEventArgs` | `IsAllowed` | Fires when SCP-049 finishes reviving a body, right before the player becomes SCP-049-2. Contains `Scp049` and `Target`. Raised after the game's checks; cancelling leaves the player dead and the body in place. |
| `Scp096Enraging` | `all` | `Scp096EnragingEventArgs` | `IsAllowed` | Fires when SCP-096 starts to enrage. Contains `Scp096`. `v5`–`v9`: the rage meter fills up (cancel resets it); `v10`–`v11`: the wind-up starts, also from the RA command (cancel clears its targets); `v12+`: SCP-096 enrages after being looked at. Looking at it again raises the event again. |
| `Scp096RageEnded` | `all` | `Scp096RageEndedEventArgs` | — | Fires when the rage ends and SCP-096 starts calming down. Contains `Scp096`. Informational; not raised when SCP-096 dies or changes role while enraged. |
| `Scp106Containing` | `v5`–`v11` | `Scp106ContainingEventArgs` | `IsAllowed` | Fires when a player presses the femur breaker. Contains `Player` (who pressed). Raised after the game's checks (someone in the lure cage, breaker not used yet, range); cancelling prevents the recontainment and the button can be pressed again. `v7+`: not raised when every SCP-106 is in god mode (the game does nothing then). The femur breaker was removed in `v12`. |
| `Scp079GainingExperience` | `v8+` | `Scp079GainingExperienceEventArgs` | `Amount`, `IsAllowed` | Fires for every experience gain of SCP-079 (kills, interactions, generators, ...). Contains `Scp079` and `Amount`. `v12+`: the game uses whole numbers, `Amount` is rounded. |
| `Scp079GainingLevel` | `v8+` | `Scp079GainingLevelEventArgs` | `IsAllowed` | Fires when an experience gain is about to level SCP-079 up (raised right after `Scp079GainingExperience`, with its final amount). Contains `Scp079`, `CurrentLevel` and `NewLevel` (access tiers, 1 = first; when one gain skips levels `NewLevel` is the last one). Cancelling keeps the level and caps the experience just below the next threshold. Forced level changes (RA, plugins) are not reported. |
| `Scp079InteractingDoor` | `v8+` | `Scp079InteractingDoorEventArgs` | `IsAllowed` | Fires when SCP-079 opens or closes a door, after the game's checks (energy, door not moving or locked against SCP-079). Contains `Scp079` and `Door`. Cancelling leaves the door and spends no energy. `v10+`: `PlayerEvents.InteractingDoor` is raised afterwards too, with SCP-079 as the player. |
| `Scp079LockingDoor` | `v8+` | `Scp079LockingDoorEventArgs` | `IsAllowed` | Fires when SCP-079 locks a door, after the game's checks. Contains `Scp079` and `Door`. Cancelling leaves the door unlocked and spends no energy. Unlocking is not reported. `v12+`: chained after the NW `Scp079LockDoor` event. |
| `Scp079InteractingTesla` | `v8+` | `Scp079InteractingTeslaEventArgs` | `IsAllowed` | Fires when SCP-079 triggers the tesla gate in its room, after the game's checks. Contains `Scp079` and `TeslaGate`. Cancelling prevents the burst and spends no energy. `v12+`: chained after the NW `Scp079UseTesla` event. |
| `Scp079InteractingElevator` | `v8+` | `Scp079InteractingElevatorEventArgs` | `IsAllowed` | Fires when SCP-079 sends an elevator, after its energy check. Contains `Scp079` and `Elevator`. Cancelling keeps the elevator in place and spends no energy. Raised before the elevator's own checks (like `PlayerEvents.InteractingElevator`). |
| `Scp079LockingDown` | `v8+` | `Scp079LockingDownEventArgs` | `IsAllowed` | Fires when SCP-079 locks down the room it is looking at, after the game's checks (energy, no destroyed doors, cooldown). Contains `Scp079` and `Room` (may be `null`). Cancelling prevents the lockdown and spends no energy. `v12+`: chained after the NW `Scp079LockdownRoom` event. |
| `Scp079UsingSpeaker` | `v8`–`v11` | `Scp079UsingSpeakerEventArgs` | `IsAllowed` | Fires when SCP-079 starts talking through a room speaker, after the game's checks. Contains `Scp079` and `Room` (may be `null`). Cancelling keeps SCP-079 silent and spends no energy. `v12+` has no server request for this (SCP-079 talks through the nearest speaker). |
| `Scp106CreatingPortal` | `v5`–`v11` | `Scp106CreatingPortalEventArgs` | `IsAllowed` | Contains `Scp106`, `PositionX/Y/Z`. Fires when SCP-106 places its portal, after the game's checks. Cancelling keeps the previous portal (`v6` refunds the 100 points). |
| `Scp106Teleporting` | `v6`–`v11` | `Scp106TeleportingEventArgs` | `IsAllowed` | Contains `Scp106`, `PositionX/Y/Z` (portal). Fires when SCP-106 starts teleporting to its portal, after the game's checks. Cancelling keeps SCP-106 in place (`v6` refunds the points). `v5` teleports on the client. |
| `Scp106UsingHuntersAtlas` | `v12+` | `Scp106UsingHuntersAtlasEventArgs` | `IsAllowed` | Contains `Scp106`, `PositionX/Y/Z`, `Room`. Fires when SCP-106 submerges to travel with the Hunter's Atlas, after the game's checks (cooldown, vigor for the distance). Cancelling keeps SCP-106 above ground. |
| `Scp106Stalking` | `v12+` | `Scp106StalkingEventArgs` | `IsAllowed` | Contains `Scp106`. Fires when SCP-106 enters the stalk, after the game's checks. Cancelling keeps it above ground. Leaving the stalk is not reported. |
| `Scp096AddingTarget` | `v10+` | `Scp096AddingTargetEventArgs` | `IsAllowed` | Contains `Scp096`, `Target`. Fires when a player becomes a target (looked at the face or attacked). Cancelling keeps the player off the list; targets are checked every frame, so a cancelled player is reported again while still looking. `v5`–`v9` have no target list. `v12+`: chained after the NW `Scp096AddingTarget` event. |
| `Scp096Charging` | `v10+` | `Scp096ChargingEventArgs` | `IsAllowed` | Contains `Scp096`. Fires when SCP-096 starts a charge, after the game's checks. Cancelling prevents the charge. `v12+`: chained after the NW `Scp096Charging` event. |
| `Scp096PryingGate` | `v10+` | `Scp096PryingGateEventArgs` | `IsAllowed` | Contains `Scp096`, `Gate`. Fires when SCP-096 pries a gate open, after the game's checks (enraged, gate closed and not locked against prying). Cancelling keeps the gate closed. `v12+`: chained after the NW `Scp096PryingGate` event. |
| `Scp173PlacingTantrum` | `v11+` | `Scp173PlacingTantrumEventArgs` | `IsAllowed` | Contains `Scp173`. Fires when SCP-173 places a tantrum, after the game's checks (cooldown, not observed). Cancelling prevents it and its cooldown. |
| `Scp173UsingBreakneck` | `v11+` | `Scp173UsingBreakneckEventArgs` | `IsAllowed` | Contains `Scp173`. Fires when SCP-173 activates Breakneck Speeds (after the cooldown check). Cancelling keeps it off. Deactivating is not reported. |
| `Scp173Blinking` | `v11+` | `Scp173BlinkingEventArgs` | `IsAllowed` | Contains `Scp173`, `PositionX/Y/Z`. Fires when SCP-173 blinks, after the game's checks (ready, distance, free space). Cancelling keeps SCP-173 in place with the blink still ready. `v5`–`v10` blink on the client. |
| `Scp939PlacingAmnesticCloud` | `v12+` | `Scp939PlacingAmnesticCloudEventArgs` | `IsAllowed` | Contains `Scp939`. Fires when SCP-939 starts creating an amnestic cloud (ability ready). Cancelling prevents the cloud; the game still applies its short "failed" cooldown. |
| `Scp939Lunging` | `v12+` | `Scp939LungingEventArgs` | `IsAllowed` | Contains `Scp939`, `Target` (may be `null`). Fires when SCP-939's lunge reaches the server (ready or already triggered), before the hit checks. Cancelling turns it into a miss (no damage); the client-predicted lunge animation still plays. |
| `Scp049UsingSense` | `v12+` | `Scp049UsingSenseEventArgs` | `IsAllowed` | Contains `Scp049`, `Target`. Fires when SCP-049 marks a target, after the vision check. Cancelling prevents the mark; the ability stays ready. |
| `Scp049UsingCall` | `v12+` | `Scp049UsingCallEventArgs` | `IsAllowed` | Contains `Scp049`. Fires when SCP-049 uses Call, after the cooldown check. Cancelling prevents it. |

> [!NOTE]
> The prefixes replaying the game's checks skip the network rate limits (`v9+`), so in rare spam cases an event can be raised for a request the game then drops.
>
> SCP ability events on `v12+` that wrap a game call or insert a check (Hunter's Atlas, stalk, breakneck, blink, amnestic cloud, lunge, sense, and the events chained after NW events) are IL patches; if a game update moves the anchor, the console logs `Failed to patch the <event> SCP event.` and only that event stops working.
>
> SCP-079 exists since `v6`, but `v6`–`v7` have no interactions or experience, so its events start at `v8`. On `v8`–`v11` every interaction is one `CmdInteract` command; door lock, tesla, lockdown and speaker replay its checks, door and elevator are raised from the game methods the command calls.

---

## Player Wrapper State Used by Events

The `Player` wrapper maintains persistent tracking state utilized across various events:

| Property | Supported Versions | Type | Description |
| :--- | :---: | :--- | :--- |
| `Player.Cuffer` | `all` | `Player?` | The player who handcuffed this player, or `null` if unconstrained. |
| `Player.IsCuffed` | `all` | `bool` | Whether the player is handcuffed, including admin cuffs without a cuffer (`v10` `ForceCuff`, `v11+` RA `disarm`), for which `Cuffer` is `null`. |
| `Player.SpectatedPlayer` | `v11+` | `Player?` | The current spectated target as reported by the client. Always returns `null` on versions prior to `v11`. |
| `Player.Position` | `all` | `Vector3` | Teleports the player to the target coordinate across all server versions (used by `PlayerSpawning`). |

---

## Adding a New Event (Contributors)

When contributing a new event to the LegacyLab codebase, follow this standard procedure:

1. **Verify Version Support:**
   - Inspect the target logic across decompiled assemblies for `v5`, `v7`, `v9`, `v11`, `v13` and `v14`.
   - Prefer events supported uniformly on all versions. If older server builds lack necessary structures, document the version boundary and note whether a fallback is possible.

2. **Define EventArgs & Event Signature:**
   - Create the arguments class in `LegacyLab.API/Events/EventArgs/{Category}/`.
   - Declare the event and its static `InvokeSafely` raiser inside `{Category}Events.cs`.
   - Add the virtual `On{Event}` method to `LegacyLab.API.Events.EventModule.{Category}.cs`.

3. **Implement Harmony Patches:**
   - Place patches in `LegacyLab.API/Events/Patches/{Category}/`.
   - Guard version differences using `SERVER_GE_{N}` / `SERVER_LE_{N}` preprocessor directives.
   - Patch central state mutations (e.g. setters or single dispatcher methods) rather than individual caller locations to guarantee coverage.

4. **Verify Compilation Across All Versions:**
   - Run `.\build.ps1` to ensure all 10 supported versions compile without new warnings.
   - Validate that Harmony target methods exist on every supported version.

5. **Add Test Verification Handlers:**
   - Implement test handlers and diagnostic command hooks in `LegacyLab.ExamplePlugin`.
   - Add a corresponding verification scenario and matrix entry to [Testing.md](Testing.md).

6. **Update Documentation:**
   - Add the event definition, arguments, and notes to this reference document.
