# API Overview

A tour of the main types in `LegacyLab.API`. The [API reference](xref:LegacyLab.API.Features.Wrappers) has every member. Version-limited members are marked with the versions that support them. How unsupported features behave, and how to check them at runtime, is described in [Version Support](VersionSupport.md).

---

## Wrappers (`LegacyLab.API.Features.Wrappers`)

- **`Player`**:
  - **Identity & Info**: `Id`, `UserId`, `Nickname`, `DisplayNickname`, `CustomInfo` (`v9+`), `IpAddress`, `GameObject`, `Connection`, `IsHost`.
  - **Roles & State**: `RoleType`, `Team` (`LegacyLab.API.Enums.Team`), `IsAlive`, `IsDead`, `IsScp`, `IsFoundationForces` (`IsMtf`), `IsChaos`, `IsHuman`, `IsTutorial`, `SetRole(RoleType)`.
  - **Health & Combat**: `Health`, `MaxHP`, `Heal()`, `Heal(float)`, `SetHP(int)`, `Hurt(float, DamageType, string)`, `Kill(DamageType)`.
  - **Artificial Health** *(v9+; v5–v8 have no AHP, `Player.SupportsArtificialHealth` = `false`)*: `ArtificialHealth` (get/set, setting replaces all AHP), `MaxArtificialHealth`, `AddArtificialHealth(amount, limit, decay, efficacy, sustain, persistent)`, `ClearArtificialHealth()`. `null` parameters use the game defaults (`v11+`) or keep the player's current values (`v9`–`v10`). `v9`: decay fixed at 0.75/s, client shows 0–255. `v9`–`v10` have one AHP pool, so limit/decay/efficacy stay set for the player; `sustain`/`persistent` are `v11+` only.
  - **Status Effects** *(v9+; `Player.SupportsEffects`)*: `Effects` / `ActiveEffects` (`StatusEffect` list), `GetEffect(EffectType)` / `GetEffect(string)` (enum or game class name, `null` if the effect does not exist on the version), `HasEffect(type)`, `EnableEffect(type, duration = 0, addDuration = false)`, `SetEffect(type, intensity, duration, addDuration)`, `DisableEffect(type)`, `DisableAllEffects()`. `StatusEffect`: `Name`, `Type`, `IsEnabled`, `Intensity` (get/set), `MaxIntensity`, `TimeLeft` (get/set, 0 = no limit), `SetDuration(seconds, add)`, `Disable()`. Each version has its own effects (listed per member of `EffectType`); `v9` has only `Scp207`, `Invisible` (SCP-268), `Corroding`, `Sinkhole`, on/off without durations.
  - **Stamina** *(v10+; v5–v9 have no stamina, `Player.SupportsStamina` = `false`)*: `Stamina` (get/set, percent 0–100). SCPs do not use stamina. Unlimited sprint: the game's `Invigorated` effect (`EnableEffect(EffectType.Invigorated)`).
  - **Dummies** *(v13+; `Dummy.IsSupported`)*: `Dummy.Spawn(nickname, role = Tutorial)` creates a server-controlled fake player (no client behind it), `Dummy.List`, `Dummy.Get(...)`, `dummy.Player` (control it through the normal `Player` API: role, position, items, health, effects, ...), `dummy.Destroy()`, `Dummy.DestroyAll()`, `Player.IsDummy` / `Player.Dummy`. Dummies are left out of the role assignment at round start and of respawn waves, but alive dummies in a team count for the round end. RA kick/ban removes them.
  - **Transform & Teleportation**: `Position` (`PositionX`/`Y`/`Z`), `Rotation`, `Scale` (`ScaleX`/`Y`/`Z`, synced to clients on `v9+` Mirror), `Room` (`Room`), `Zone` (`ZoneType`), `Teleport(Vector3)`, `Teleport(float, float, float)`, `Teleport(Player)`, `Teleport(Door)`, `Teleport(Room)`, `Teleport(RelativePosition)`, `TeleportTo(Room)`, `TeleportTo(RelativePosition)`, `TeleportTo(Door)`, `TeleportTo(Player)`, `TeleportTo(float, float, float)`, `SetRotation(...)`, `SetScale(...)`.
  - **Flags & Moderation**: `IsGodModeEnabled`, `IsBypassModeEnabled`, `IsNoclipEnabled`, `IsMuted`, `IsIntercomMuted`, `Kick(string)`, `Ban(string, TimeSpan, Player issuer = null)`, `Ban(string, int)` (duration in the version's unit: minutes up to v9, seconds from v10), `Disconnect(string)`, `BadgeText`, `BadgeColor`.
  - **Remote Admin group** *(v6+)*: `Group` (get/set `UserGroup`, applied right away), `RemoteAdminGroup` (group name), `PermissionGroup` (LegacyLab permission group). See `RemoteAdminGroups`.
  - **Inventory**: `Items`, `CurrentItem`, `IsInventoryFull`, `HasItem(ItemType)`, `CountItem(ItemType)`, `AddItem(ItemType)`, `RemoveItem(Item)`, `ClearInventory()`.
  - **Networking & Per-Observer Desync**: `HideFrom(Player)`, `ShowTo(Player)`, `HideFromAll()`, `ShowToAll()`, `IsHiddenFrom(Player)`, `IsHiddenFromAll`, `IsHiddenFromAny`, `ChangeAppearance(RoleType, Player/IEnumerable<Player>)`, `SendFakeNickname(string, Player/IEnumerable<Player>)`, `SendFakeCustomInfo(string, Player)`, `SendFakeBadge(string, string, Player/IEnumerable<Player>)`, `SendFakeScale(Vector3/float, Player/IEnumerable<Player>)`, `SendFakePosition(Vector3/float, Player)`, `Resync(Player/IEnumerable<Player>)`, `ResyncToAll()`.
  - **Communication**: `Broadcast(string, ushort, bool)`, `ShowHint(string, float)`, `Hud` (see [HUD](Hud.md)), `ClearBroadcasts()`, `SendConsoleMessage(string, string)`.
- **`Server`**:
  - `Players`, `PlayerCount`.
  - `Broadcast(string, ushort, bool)`, `ClearBroadcasts()`, `ShowHint(string, float)`, `SendConsoleMessage(string, string)`.
  - `BanPlayer(Player, string reason, long seconds, Player issuer = null)`, `BanUserId(string, long seconds, string reason, string issuer)`, `BanIp(string, long seconds, string reason, string issuer)` (shortcuts to `Bans`).
  - `RegisterRaCommand(string, Action<RaContext>, description, usage, aliases, permission)`, `UnregisterRaCommand(string)` (same as `Hooks.Register` / `Hooks.Unregister`).
  - Running commands *(all versions)*: `ExecuteCommand(string)` runs a server console command and returns what it printed; `ExecuteRemoteAdminCommand(string)` runs a Remote Admin command as the server (full permissions) and returns its replies without the `PROGRAM#` prefix. Plugin events, `[Command]`s and `RegisterRaCommand` programs apply as usual. Both must be called on the main thread (otherwise `InvalidOperationException`); the overloads taking an `Action<string>` can be called from any thread and deliver the output on the main thread. Only output printed while the command runs is returned; it still shows in the server console (on `v5`–`v7` a console command's result is only returned). On `v5`–`v8` Remote Admin commands run through the host's Remote Admin processor; replies that are not text (the RA player list) are not returned there.
- **`Bans`** *(all versions, over the game's own ban files)*:
  - `Ban(Player, TimeSpan, reason, issuer)` (online, through the game's ban flow), `BanUserId(userId, TimeSpan, reason, issuer, nickname)`, `BanIp(ip, TimeSpan, reason, issuer, nickname)` (no player needed; online matches are disconnected).
  - `UnbanUserId(userId)`, `UnbanIp(ip)`, `IsBanned(userId)`, `IsIpBanned(ip)`, `IsBanned(Player)`, `GetBan(id, BanKind)`, `GetBans(BanKind)`, `GetAllBans()`.
  - `BanEntry`: `Kind`, `Id`, `Nickname`, `Reason`, `Issuer`, `IssuedAt`, `ExpiresAt`, `Duration`, `Remaining`, `IsExpired`.
  - User ids are accepted with or without `@steam`; v5–v8 store bare SteamID64s and v9+ `...@steam`. `ToNativeDuration`/`FromNativeDuration` convert to the game's own unit.
- **`RemoteAdminGroups`** *(v6+; `IsSupported`)*:
  - `Create(name, badgeText, badgeColor, permissions, cover, hiddenByDefault, kickPower, requiredKickPower)` builds a group from your own rank, `SetGroup(Player, UserGroup/string, byAdmin)`, `GetGroup(Player)`, `ResetGroup(Player)` (back to the config), `Get(name)`, `GetName(group)`, `Register(name, group)`, `GetPermissionValue(names)`, `FullPermissions`.
- **`ReservedSlots`** *(v7+; `IsSupported`)*: `Grant(id)`, `Revoke(id)`, `GetGranted()`, `Has(id)`, `Reload()`, `Capacity` (extra places; settable on v9+). v7–v8 reserve by IP address, v9+ by user id. A slot only opens the extra places from `reserved_slots`, which defaults to the number of file entries (0 with an empty file), so raise `Capacity` or the config when granting at runtime.
- **`Round`**:
  - `IsStarted`, `IsEnded`, `IsLobby`, `RoundLock`, `LobbyLock`, `Duration`, `LobbyTimeRemaining`, `RoundNumber`, `Kills`, `EscapedClassD`, `EscapedScientists`, `SurvivingSCPs`, `Zombies`.
  - `Start()`, `Restart()`, `End()`.
- **`Respawn`**:
  - `TimeUntilRespawn` (get/set), `NextKnownTeam` (get/set `Team`), `IsSpawning`.
  - Tickets *(v10–v11 and v14+, `SupportsTickets`; on v14 these are the respawn tokens of the main MTF / Chaos wave)*: `GetTickets(Team)`, `GrantTickets(Team, int, overrideLocks)`, `SetTickets(Team, int)`.
  - Tokens *(v12–v13, `SupportsTokens`; v14 replaced them with per-wave tokens, see Tickets)*: `GetTokens(Team)`, `GrantTokens(Team, float)`, `RemoveTokens(Team, float)`, `ResetTokens()`, `GetDominance(Team)`, `ForceDominance(Team, float)`, `DominatingTeam`. Tickets and tokens are different mechanics; neither is emulated on the other versions.
  - `SpawnMtf()`, `SpawnChaos()`, `Spawn(Team)`.
- **`Cassie`**:
  - `IsSpeaking`, `Message(string words, bool makeHold = false, bool makeNoise = true, bool isSubtitles = false)`, `GlitchyMessage(string words, float glitchChance, float jamChance)`, `Clear()`, `CalculateDuration(string words, bool rawNumber = false, float speed = 1f)`.
- **`Warhead`**:
  - `IsLeverArm` (lever status), `IsInProgress`, `IsDetonated`, `IsLocked`, `IsKeycardEntered` (button unlocked), `DetonationTimer`.
  - `Start()`, `Stop()`, `Detonate()`.
- **`Decontamination`**:
  - `IsDecontaminating`, `IsEnabled`, `ElapsedTime`, `CurrentPhase`.
  - `Disable()`, `Enable()`, `ForceDecontamination()`.
- **`Intercom`**:
  - `Speaker`, `IsSpeaking`, `RemainingCooldown`, `SpeechRemainingTime`, `CustomText`.
  - `Reset()`.
- **`Scp914`**:
  - `KnobStatus` (`Scp914KnobSetting`: `Rough`, `Coarse`, `OneToOne`, `Fine`, `VeryFine`), `ConfigMode` (`Scp914Mode`: `Dropped`, `Inventory`, `DroppedAndInventory`, `DroppedAndPlayerTeleport`, `Held`, `DroppedAndHeld`), `IsWorking`, `IsLocked`, `IntakePosition`, `OutputPosition`, `MoveVector`, `IntakeChamberSize`, `GameObject`.
  - `Activate()` / `Start()`, `ChangeKnobStatus()`, `OpenDoors()`, `CloseDoors()`, `UpgradeNow()`, `GetPlayersInIntake()`, `GetPlayersInOutput()`, `GetPickupsInIntake()`, `GetPickupsInOutput()`, `TeleportToIntake(Player)`, `TeleportToOutput(Player)`, `GetOutputItemType(ItemType, Scp914KnobSetting)`.
- **`Door`**:
  - `Door.List`, `Door.Get(...)`, `Name`, `IsOpen`, `IsLocked`, `IsDestroyed`, `Position`, `Rotation`, `NetworkIdentity`.
  - `Open()`, `Close()`, `Toggle()`, `Lock()`, `Unlock()`, `Destroy()`, `SendFakeState(bool, Player/IEnumerable<Player>)`, `SendFakeLock(bool, Player/IEnumerable<Player>)`, `Resync(Player/IEnumerable<Player>)`, `ResyncToAll()`.
- **`Elevator`**:
  - `Elevator.List`, `Elevator.Get(...)`, `Name`, `Status` (`ElevatorStatus.Up`, `Down`, `Moving`), `IsMoving`, `IsOperative`, `IsLocked`, `Position` (`PositionX`/`Y`/`Z`).
  - `Use()`, `Lock()`, `Unlock()`.
- **`TeslaGate`**:
  - `TeslaGate.List`, `TeslaGate.Get(...)`, `InProgress`, `InactiveTime` (`v11+`), `Position` (`PositionX`/`Y`/`Z`), `Rotation`.
  - `Trigger(bool isInstant = false)`, `IsPlayerInRange(Player)`.
- **`Locker`** *(all versions)*:
  - `Locker.List`, `Locker.Get(...)`, `Locker.GetClosest(x, y, z, maxDistance)`, `Position` (`PositionX`/`Y`/`Z`), `Room`, `ChamberCount`, `IsChamberOpen(int)`, `SetChamberOpen(int, bool)` (skips keycard checks; sound/animation like a player), `IsOpen` (any chamber; setting opens/closes all).
  - `v5`–`v7`: lockers are search spots with one item and one "chamber" (open = already searched). `v8`: one door. `v9+`: several chambers.
- **`Generator`** *(v8+; `Generator.IsSupported`, empty list before v8)*:
  - `Generator.List`, `Generator.EngagedCount`, `Generator.GetClosest(...)`, `Position`, `Room`, `IsOpen`, `IsUnlocked`, `IsActivating` (`v8`–`v10`: tablet inserted, setting it inserts/ejects a tablet; `v11+`: lever), `IsEngaged`, `TimeLeft` (get/set), `ActivationTime`, `Engage()` (counts for SCP-079 recontainment and CASSIE; `v8`–`v10` finish after ~2 s with the tablet ejected; several engaged at once finish 3 s apart so each is announced once).
- **`Ragdoll`** *(all versions)*:
  - `Ragdoll.List`, `Ragdoll.Get(...)`, `Ragdoll.GetBy(Player)`, `Owner` (`null` after they left), `Nickname` (`v9`: from the owner only), `Role` (`v9`–`v10`: found from the body model; `v9` MTF ranks share one), `DamageType`, `Position`, `Rotation`, `Room`, `Destroy()`.
- **`Item` & `Pickup`**:
  - `Pickup.List`, `Pickup.CreateAndSpawn(...)`, `Pickup.SpawnFor(ItemType, Player/IEnumerable<Player>, ...)` (per-player ghost pickup), `HideFrom(Player)`, `HideFromAll()`, `ShowTo(Player)`, `ShowToAll()`, `Resync(Player/IEnumerable<Player>)`, `ResyncToAll()`, `ClearAll()`, `ClearAll(ItemType)`, `Destroy()`, `Type`, `Serial`, `Durability`, `Ammo`, `MaxAmmo`, `AttachmentsCode`, `SightAttachment`, `BarrelAttachment`, `OtherAttachment`, `Position`, `Rotation`, `Scale`, `Room`, `IsLocked`, `InUse`.
- **`Map`**:
  - `Seed` (random seed sync across `v5`–`v14`), `Rooms` (`Room.List`), `GetRoom(RoomType)`, `GetRoom(string)`, `GetRoomAt(Vector3)`, `GetZone(Vector3)`.
  - Lights (facility or one zone): `Blackout(seconds, zone)` (`v8`: HCZ only, 10 s steps; `v9`: HCZ or whole facility; `v10+`: any zone), `SetLightsEnabled(bool, zone)` (`v10+`), `SetLightIntensity(x, zone)` (`v10`–`v12`), `SetLightColor(r, g, b / "#hex", zone)`, `ResetLightColor(zone)` (`v11+`), `SupportsRoomLights` / `SupportsLightIntensity` / `SupportsLightColor`. Unsupported calls return `false` and log a warning once.
  - `ClearPickups()` (clears all item pickups), `ClearPickups(ItemType)`, `ClearRagdolls()` (server-wide despawn and cleanup of player ragdolls across all versions).
- **`Room`**:
  - `Room.List`, `Room.Get(...)`, `Type` (`RoomType`), `Zone` (`ZoneType`), `Name`, `Position` (`PositionX`/`Y`/`Z`), `Rotation`, `TransformPoint(Vector3)`, `InverseTransformPoint(Vector3)`, `Players`, `Doors`, `Pickups`.
  - Lights: `HasLights`, `LightsEnabled` (`v10+`), `Blackout(seconds)` (`v10+`), `LightIntensity` / `SetLightIntensity(x)` (`v10`–`v12`; the game removed intensity in `v13`), `SetLightColor(r, g, b)` / `SetLightColor("#hex")` / `ResetLightColor()` (`v11+`; on `v11`–`v12` it uses the warhead light override, so the warhead can replace it).

---

## Other Features (`LegacyLab.API.Features`)

- **`RelativePosition`**:
  - Represents spatial coordinates relative to a facility room or room type (`RelativePosition(Room, offset)`, `RelativePosition(RoomType, offset)`, `RelativePosition(Vector3)`).
  - Automatically translates to world `Vector3` coordinates across any procedural seed and layout. Valid across round restarts and plugin static initializers.
- **`NetworkHelper`**:
  - Cross-version low-level networking utilities supporting both **UNet (`v5`–`v8`)** and **Mirror (`v9`–`v14`)**:
  - `SendDestroyMessage(NetworkIdentity, Player/IEnumerable<Player>)` — destroys a networked object on specific client(s) while keeping it spawned on the server.
  - `SendSpawnMessage(NetworkIdentity, Player/IEnumerable<Player>)` / `ResyncNetworkIdentity(NetworkIdentity, Player)` — spawns or refreshes a networked object (including `transform.localScale` and initial `SyncVar` state) for specific client(s).
  - `SendFakeSyncVars(NetworkIdentity, NetworkBehaviour, Action applyFakeState, Action restoreRealState, Player/IEnumerable<Player>)` — sends spoofed `SyncVar` values to targeted client(s) and immediately restores server state and clears dirty bits (`ClearAllDirtyBits()`).

---

## Version-Independent Enums (`LegacyLab.API.Enums`)

Because underlying game enums change numeric values or do not exist across all versions (`v5`–`v14`), LegacyLab provides version-independent smart enum classes with value equality (`==`, `!=`, `.Equals`) and parsing helpers:

- **`RoomType`** (`RoomType.LczClassD`, `RoomType.Lcz914`, `RoomType.LczArmory`, `RoomType.Hcz049`, `RoomType.HczTesla`, `RoomType.EzGateA`, `RoomType.Surface`, `RoomType.Pocket`, `RoomType.TryParse(...)`, etc.)
- **`ZoneType`** (`ZoneType.LightContainment`, `ZoneType.HeavyContainment`, `ZoneType.Entrance`, `ZoneType.Surface`, `ZoneType.PocketDimension`, `ZoneType.Unknown`)
- **`RoleType`** (`RoleType.ClassD`, `RoleType.Scp173`, `RoleType.NtfCaptain`, `RoleType.None`, `RoleType.Team`, `RoleType.TryParse(...)`, etc.)
- **`Team`** (`Team.SCPs` / `Team.SCP`, `Team.FoundationForces` / `Team.MTF`, `Team.ChaosInsurgency` / `Team.CHI`, `Team.Scientists` / `Team.RSC`, `Team.ClassD` / `Team.CDP`, `Team.Dead` / `Team.RIP`, `Team.OtherAlive` / `Team.Tutorial` / `Team.TUT`, `Team.Flamingos`, `Team.None`, `Team.TryParse(...)`)
- **`ItemType`** (`ItemType.KeycardO5`, `ItemType.GunE11SR`, `ItemType.Medkit`, `ItemType.SCP500`, etc.)
- **`DamageType`** (`DamageType.Tesla`, `DamageType.Nuke`, `DamageType.Falldown`, `DamageType.Scp173`, `DamageType.E11StandardRifle`, etc.)
- **`LeadingTeam`** (`LeadingTeam.FacilityForces`, `LeadingTeam.ChaosInsurgency`, `LeadingTeam.Anomalies`, `LeadingTeam.Draw`)
- **`ElevatorStatus`** (`ElevatorStatus.Up`, `ElevatorStatus.Down`, `ElevatorStatus.Moving`)
- **`Scp914KnobSetting`** (`Scp914KnobSetting.Rough`, `Coarse`, `OneToOne`, `Fine`, `VeryFine`)
- **`Scp914Mode`** (`Scp914Mode.Dropped`, `Inventory`, `DroppedAndInventory`, `DroppedAndPlayerTeleport`, `Held`, `DroppedAndHeld`)

---

## Networking & Desync Examples

Per-observer desync: visibility, fake appearance, ghost pickups and fake doors.

```csharp
// Hide player A only from player B (or from everyone)
playerA.HideFrom(playerB);
playerA.ShowTo(playerB);

// Disguise an SCP-049 as a Class-D Personnel for a specific observer (or all players)
scpPlayer.ChangeAppearance(RoleType.ClassD, observer);

// Send a fake nickname, badge, or scale to a specific observer
playerA.SendFakeNickname("D-9341", observer);
playerA.SendFakeBadge("Site Director", "red", observer);
playerA.SendFakeScale(0.5f, observer);

// Spawn a ghost pickup on the ground that ONLY the target player can see
Pickup ghostCard = Pickup.SpawnFor(ItemType.KeycardO5, targetPlayer);

// Spoof a door's open/closed or lock state for a single player
door.SendFakeState(isOpen: true, targetPlayer);
door.SendFakeLock(isLocked: true, targetPlayer);

// Restore any spoofed/desynced player, door, or pickup back to real server state
playerA.Resync(observer);      // or playerA.ResyncToAll();
door.Resync(targetPlayer);     // or door.ResyncToAll();
ghostCard.Resync(targetPlayer); // or ghostCard.ResyncToAll();
```
