# Events Reference

Every event LegacyLab raises, which game versions raise it, what a handler can change, and the version-specific
behaviour a plugin author has to know about.

- [How events work](#how-events-work)
- [Reading the tables](#reading-the-tables)
- [ServerEvents](#serverevents)
- [RoundEvents](#roundevents)
- [PlayerEvents](#playerevents)
- [WarheadEvents](#warheadevents)
- [DecontaminationEvents](#decontaminationevents)
- [IntercomEvents](#intercomevents)
- [Scp914Events](#scp914events)
- [Player wrapper state used by events](#player-wrapper-state-used-by-events)
- [Adding a new event (contributors)](#adding-a-new-event-contributors)

For in-game verification of each event see [Testing.md](Testing.md).

---

## How events work

### Subscribing

**`EventModule` (recommended).** Override the `On*` methods you need. Every non-abstract `EventModule` subclass in a
plugin assembly is instantiated and registered automatically while `Plugin.AutoRegisterModules` is `true` (default),
and unregistered when the plugin is disabled. Other objects can be registered with `EventManager.RegisterHandler(obj)`.

```csharp
public class MyEvents : EventModule
{
    public override void OnPlayerHandcuffing(PlayerHandcuffingEventArgs ev)
    {
        if (ev.Target.IsScp)
            ev.IsAllowed = false;
    }
}
```

A module can be split into several files with `partial` (see `LegacyLab.ExamplePlugin/Events/`).

**Static events.** Each category is a static class (`ServerEvents`, `RoundEvents`, `PlayerEvents`, `WarheadEvents`,
`DecontaminationEvents`, `IntercomEvents`, `Scp914Events`):

```csharp
PlayerEvents.PlayerSpawning += OnPlayerSpawning;
```

**Handler names for `RegisterHandler`.** A public method `On{X}` of an arbitrary object is bound to event `E` of
`{Category}Events` when its parameters match and `X` equals `E`, `{Category}E`, or `E` with `{Category}` inserted
anywhere (e.g. `OnChangingWarheadLever` → `WarheadEvents.ChangingLever`). Each method binds to at most one event.

### Exceptions in handlers

Handlers are invoked one by one. An exception thrown by a handler is logged with the owning plugin's name as the
prefix and does **not** stop the remaining handlers or the game code that raised the event:

```
[MyPlugin] [ERROR] Handler MyPlugin.MyEvents.OnPlayerHurting threw while handling event 'PlayerHurting':
System.NullReferenceException: ...
```

### Conventions

| Member | Meaning |
| :--- | :--- |
| `IsAllowed` | Set to `false` to cancel. Present only on events that can really be cancelled. |
| `Response` | Text sent back to whoever triggered the action when it is cancelled (commands, bans, mutes). |
| `IsSuccess` | Whether `Response` is shown as a success (green) or a failure (red). |
| `Position` + `PositionX/Y/Z` | Plugins usually do not reference `UnityEngine`, so every `Vector3` is also exposed as three `float`s. |
| `-ing` / `-ed` pairs | `-ing` runs before the action (can usually change/cancel it), `-ed` after it (informational). |

---

## Reading the tables

- **Versions**: game versions that raise the event. `all` = v5–v13.
- **Writable**: properties a handler may change. `IsAllowed` = the event can be cancelled.
- Every `PlayerEvents` args type has a `Player` property unless the table lists other subjects (`Cuffer`, `Target`, ...).

---

## ServerEvents

| Event | Versions | Properties | Writable | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `WaitingForPlayers` | all | – | – | Wrapper caches (players, doors, rooms, ...) are reset right before it. Also exposed as `RoundEvents.WaitingForPlayers`; `EventModule.OnWaitingForPlayers` binds once. |
| `RemoteAdminCommandExecuting` | all | `Sender`, `Query`, `Command`, `Arguments` | `IsAllowed`, `Response`, `IsSuccess` | Every Remote Admin query (panel, or `/cmd` in the server console on v9+). `Sender` is `null` for the server console. `Command` is upper-cased. Not raised for silent panel polls (`REQUEST_DATA ... SILENT`) or, on v9+, for admin chat / internal queries (`@...`, `$...`). |
| `ConsoleCommandExecuting` | all | `Query`, `Command`, `Arguments` | `IsAllowed`, `Response` | Command typed in the server console. On v9+ a `/cmd` is then forwarded to Remote Admin and raises `RemoteAdminCommandExecuting` as well. |

---

## RoundEvents

| Event | Versions | Properties | Writable | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `WaitingForPlayers` | all | – | – | Same moment as `ServerEvents.WaitingForPlayers`. |
| `Starting` | all | – | – | |
| `Started` | all | – | – | |
| `Ending` | all | – | `IsAllowed` | Cancelling keeps the round running. |
| `Ended` | all | `Duration` | – | |
| `Restarting` | all | – | – | |
| `RespawningTeam` | all | – | `Team`, `IsAllowed` | |

---

## PlayerEvents

### Connection, moderation and commands

| Event | Versions | Properties | Writable | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `PlayerJoined` | all | `Player` | – | |
| `PlayerLeft` | all | `Player` | – | The wrapper is removed right after the event. |
| `PlayerBanning` | all | `Duration`, `Reason` | `IsAllowed`, `Response` | |
| `PlayerBanned` | all | `Duration`, `Reason` | – | |
| `PlayerMuting` / `PlayerUnmuting` | v7+ | `Issuer`, `IsIntercom` | `IsAllowed`, `Response` | Raised for the Remote Admin `MUTE`, `UNMUTE`, `IMUTE`, `IUNMUTE` commands. v5–v6 have no native mute; LegacyLab emulates it. |
| `PlayerMuted` / `PlayerUnmuted` | all | `Issuer`, `IsIntercom` | – | |
| `PlayerConsoleCommandExecuting` | v8+ | `Query`, `Command`, `Arguments` | `IsAllowed`, `Response`, `IsSuccess` | `.cmd` typed in the player's game console. v5–v7 have no player console commands. On v8–v10 the game answers every query with "Command not found.", so this event is the way to implement player commands there. |

### Role, spawn and spectating

| Event | Versions | Properties | Writable | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `PlayerChangingRole` | all | `OldRole`, `IsLite`, `IsEscaped` | `NewRole`, `IsAllowed` | Cancel a spawn here. |
| `PlayerChangedRole` | all | `OldRole`, `NewRole`, `IsLite`, `IsEscaped` | – | |
| `PlayerSpawning` | **v6+** | `Role`, `OriginalPosition` | `Position` (`PositionX/Y/Z`) | Raised after `PlayerChangingRole` when an alive role spawns at a spawnpoint; not for lite role changes that keep the player in place. **v5: not available** – the client picks its own spawnpoint; set `Player.Position` after the role change instead. |
| `PlayerEscaping` | all | `OldRole` | `NewRole`, `IsAllowed` | |
| `PlayerEscaped` | all | `OldRole`, `NewRole` | – | |
| `PlayerChangedSpectatedPlayer` | **v11+** | `Player`, `OldTarget`, `NewTarget` | – | Informational: the client decides whom it watches and tells the server afterwards. **v5–v10: not available and no fallback is possible** – those clients never tell the server. |

### Health and combat

| Event | Versions | Properties | Writable | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `PlayerHurting` | all | `Attacker`, `DamageType` | `Amount`, `IsAllowed` | |
| `PlayerHurt` | all | `Attacker`, `Amount`, `DamageType` | – | |
| `PlayerDying` | all | `Attacker`, `DamageType` | `IsAllowed` | |
| `PlayerDied` | all | `Attacker`, `DamageType` | – | |
| `PlayerShooting` | all | `Weapon`, `WeaponType`, `Target`, `SourcePosition`, `TargetPosition`, `Direction`, `Hitbox`, `Distance`, `AngleToTarget`, `ClaimedPositionDesync` (+ `X/Y/Z` variants) | `IsAllowed` | Includes shot telemetry for anti-cheat. Cancelling stops what other players see/hear, the damage and the ammo use, but **never the shooter's own animation, sound and recoil** – their client plays them before the server is told (all versions). Raised before the game's own shot validation, so it also fires for shots the game would reject. To keep the shot but skip the damage, cancel `PlayerHurting` instead. |
| `PlayerReloadingWeapon` | all | `Weapon`, `WeaponType` | `IsAllowed` | |
| `PlayerHandcuffing` | all | `Cuffer`, `Target` | `IsAllowed` | Raised only after the game's own checks (distance, held item, teams) pass. On v5–v8 a blocked cuff also keeps the target's inventory (the game would drop it). `Cuffer` can be `null` when another plugin sets the state. Admin cuffs without a cuffer (v10 `ForceCuff`, v11+ RA `disarm`) are **not** reported. |
| `PlayerUncuffing` | all | `Target`, `Cuffer`, `IsAutomatic` | `IsAllowed` | Covers players freed by someone, the RA `release` command (v10+) and automatic releases. `IsAutomatic` = the game releases the player on its own (v9+: cuffer dead/gone, lost the disarmer, too far away, or the player changed role) – these **cannot be cancelled**, `IsAllowed` is ignored. v5–v8 have no automatic release. |

### Items

| Event | Versions | Properties | Writable | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `PlayerChangingItem` | all | `OldItemType`, `NewItemType`, `NewItem` | `IsAllowed` | |
| `PlayerDroppingItem` | all | `Item`, `ItemType` | `IsAllowed` | |
| `PlayerPickingUpItem` | all | `Pickup`, `ItemType` | `IsAllowed` | |
| `PlayerUsingItem` | all | `Item`, `ItemType` | `IsAllowed` | |
| `PlayerUsedItem` | all | `Item`, `ItemType` | – | |
| `PlayerCancelledUsingItem` | **v9+** | `Item`, `ItemType` | – | Older versions cannot cancel item use. |
| `PlayerThrowingItem` | all | `Item`, `Grenade`, `ItemType` | `IsFullForce`, `IsAllowed` | |
| `PlayerThrownItem` | all | `Item`, `Grenade`, `ItemType` | – | |
| `PlayerCancelledThrowingItem` | **v11+** | `Item`, `Grenade`, `ItemType` | – | Older versions cannot cancel a throw. |

### Map interaction

| Event | Versions | Properties | Writable | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `InteractingDoor` | all | `Door` | `CanOpen`, `IsAllowed` | |
| `InteractedDoor` | all | `Door`, `IsOpen` | – | |
| `InteractingElevator` | all | `Elevator` | `IsAllowed` | |
| `InteractedElevator` | all | `Elevator` | – | |
| `TriggeringTesla` | all **except v6** | `TeslaGate` | `IsAllowed` | |

### Network hooks (advanced)

| Event | Versions | Writable | Notes |
| :--- | :--- | :--- | :--- |
| `TransmittingPosition` | all | `Receiver`, `Position` (`X/Y/Z`), `RotationHorizontal`, `IsInvisible` | Server → client position of `Player` as sent to `Receiver`. Per-observer fakes and invisibility. Raised very often – keep handlers allocation-free. The patch skips its work cheaply while nobody subscribes. |
| `SyncingPosition` | all | `NewPosition` (`X/Y/Z`), `Pitch`, `Yaw`, `IsAllowed` + read-only deltas (`Speed`, `DeltaYaw`, ...) | Client → server movement with speed and rotation telemetry. Raised every movement tick. |

---

## WarheadEvents

| Event | Versions | Properties | Writable | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `Starting` | all | `Player`, `IsAuto` | `IsAllowed` | `IsAuto` marks the automatic warhead. |
| `Started` | all | `Player`, `IsAuto` | – | |
| `Stopping` | all | `Player` | `IsAllowed` | |
| `Stopped` | all | `Player` | – | |
| `Detonating` | all | – | `IsAllowed` | |
| `Detonated` | all | – | – | |
| `ChangingLever` | all | `Player`, `CurrentState`, `NewState` | `IsAllowed` | |
| `ChangingButton` | all | `Player`, `CurrentState`, `NewState` | `IsAllowed` | Surface detonation button cover. |

---

## DecontaminationEvents

| Event | Versions | Properties | Writable |
| :--- | :--- | :--- | :--- |
| `Announcing` | all | `Phase`, `IsGlobal` | `IsAllowed` |
| `Decontaminating` | all | – | `IsAllowed` |
| `Decontaminated` | all | – | – |

---

## IntercomEvents

| Event | Versions | Properties | Writable |
| :--- | :--- | :--- | :--- |
| `Speaking` | all | `Player` | `IsAllowed` |
| `SpeechEnded` | all | `Player` | – |

---

## Scp914Events

| Event | Versions | Properties | Writable |
| :--- | :--- | :--- | :--- |
| `Activating` | all | `Player` | `KnobSetting`, `IsAllowed` |
| `Activated` | all | `Player`, `KnobSetting` | – |
| `ChangingKnobSetting` | all | `Player`, `OldKnobSetting` | `KnobSetting`, `IsAllowed` |
| `ChangedKnobSetting` | all | `Player`, `OldKnobSetting`, `KnobSetting` | – |
| `Upgrading` | all | `Players`, `Pickups` | `MoveVector`, `Mode`, `KnobSetting`, `IsAllowed` |
| `UpgradingPickup` | all | `Pickup`, `OutputItemType` | `OutputPosition`, `KnobSetting`, `IsOutputOverridden`, `IsAllowed` |
| `UpgradingPlayer` | all | `Player` | `OutputPosition`, `UpgradeItems`, `HeldOnly`, `KnobSetting`, `IsAllowed` |
| `UpgradingInventoryItem` | all | `Player`, `Item`, `OutputItemType` | `KnobSetting`, `IsOutputOverridden`, `IsAllowed` |

---

## Player wrapper state used by events

| Member | Versions | Description |
| :--- | :--- | :--- |
| `Player.Cuffer` | all | Player who handcuffed this player, or `null`. |
| `Player.IsCuffed` | all | Whether the player is handcuffed, including admin cuffs without a cuffer (v10 `ForceCuff`, v11+ RA `disarm`). |
| `Player.SpectatedPlayer` | v11+ | Player this spectator watches (as last reported by the client); always `null` before v11. |
| `Player.Position` | all | Setter teleports on every version (used by `PlayerSpawning`). |

---

## Adding a new event (contributors)

1. **Check the version range first.** Find the game code in the dnSpy MCP servers for at least v5, v7, v9, v11 and v13.
   Prefer events available on all versions; if old servers simply lack the data, document it here as *not available*
   and say whether a fallback exists.
2. Args class in `LegacyLab.API/Events/EventArgs/{Category}/`, event + `On{Event}` raiser in `{Category}Events.cs`
   (raise with `X.InvokeSafely(ev)`), and a virtual `On{Event}` in `EventModule.{Category}.cs`.
3. Harmony patch in `LegacyLab.API/Events/Patches/{Category}/`, using `SERVER_GE_N` / `SERVER_LE_N` ranges. Patch the
   single place that changes the state (a setter or a central method) rather than each caller, so actions triggered by
   the game itself are covered too.
4. Build all versions with `.\build.ps1` (0 warnings expected) and validate the Harmony targets statically.
5. Add test handlers/commands to `LegacyLab.ExamplePlugin` and a row to [Testing.md](Testing.md).
6. Add the event to this file.
