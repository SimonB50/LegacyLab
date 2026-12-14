# Version Support

Every LegacyLab build targets exactly one SCP: Secret Laboratory major version (`v5`–`v14`), but the whole API compiles on every version. Where the game lacks something, LegacyLab follows one rule:

- **Setters and actions** (`Player.Stamina = …`, `Map.SetLightColor(…)`, `Respawn.GrantTokens(…)`) do nothing, return `false`/`null` where they have a result, and log **one warning per feature**.
- **Getters** quietly return a default (`0`, `null`, `false`, an empty list) and never log.
- **Events** the version never raises are declared anyway, so handlers compile everywhere; they simply never fire.

Everything below lives in `LegacyLab.API.Features` (and `GameFeature` in `LegacyLab.API.Enums`).

## Game Versions

Each build compiles against the game assemblies in `deps/v{N}` (fetched with `fetch-deps.ps1`, listed in `deps.json`) and defines the `SERVER_IS_N` / `SERVER_GE_N` / `SERVER_LE_N` preprocessor symbols for that version.

| Version | Target Framework | Networking | Key Version Notes |
| :---: | :---: | :---: | :--- |
| **v5** (5.1.1) | `net35` | UNet | Legacy Mono .NET 3.5 runtime, `Init()` coroutine, 3-arg `HitInfo`, legacy `Pickup.inv` & `QueryProcessor.playerID`. |
| **v6** (6.2.0) | `net472` | UNet | .NET 4.7.2, MEC `_Init()` coroutine, 4-arg `HitInfo`, software `GodMode` & `BypassMode` patches. |
| **v7** | `net35` | UNet | Native `CharacterClassManager.GodMode` & `ServerRoles.BypassMode`, `Scp079PlayerScript` introduced. |
| **v8** | `net472` | UNet | `DecontaminationLCZ` controller introduced (`v8`–`v9`), weapon attachment modifiers array on `PickupInfo`. |
| **v9** | `net472` | Mirror | Transition from UNet to **Mirror** (network `localScale` sync via `SendSpawnMessage`), `Pickup.IsLocked`. |
| **v10** | `net472` | Mirror | `ReferenceHub` architecture, `PlayerMovementSync`, `DoorVariant` system (`Interactables.Interobjects`), `LightContainmentZoneDecontamination`. |
| **v11** | `net472` | Mirror | New `InventorySystem` (`ItemBase` / `ItemPickupBase`), `PlayerStatsSystem` (`HealthStat` / `DamageHandlerBase`), `CommandSystem.Core` RA processor. |
| **v12** | `net48` | Mirror | .NET 4.8, `PlayerRoles` (`PlayerRoleManager`), `FirstPersonMovementModule` (`FpcExtensionMethods`), `VoiceChatMuteFlags`. |
| **v13** (13.5.1) | `net48` | Mirror | `ServerRoles.GetColoredRoleString()` removal, `FirearmBasicMessagesHandler`, updated `Pickup.Position`/`Rotation` properties. |
| **v14** (14.2.9) | `net48` | Mirror | LabApi replaces PluginAPI, wave-based respawns (`WaveManager`), firearm modules (`MagazineModule`, `ShotBacktrackData`), new Cassie, `ElevatorChamber.ServerInteract`. Built against 14.2.9; earlier 14.x builds are untested. |

The Steam depots and manifests of these game builds, for downloading a matching client or server, are listed in [Game Builds](GameBuilds.md).

> [!NOTE]
> The [API reference](xref:LegacyLab.API.Features.Wrappers) on this site is generated from the `v14` build of `LegacyLab.API`. On other versions, check the supported versions noted on each member.

## `GameVersion`

| Member | Description |
| :--- | :--- |
| `Major` | The major version this build targets (5–14). |
| `Oldest` / `Newest` | The oldest/newest major version LegacyLab supports. |
| `Full` | The game's own version string, e.g. `13.5.1` (same as `GameInfo.GetVersion()`). |
| `Is(n)`, `IsAtLeast(n)`, `IsAtMost(n)`, `IsBetween(min, max)` | Compare `Major`. |

Plugins built per version can use the `SERVER_IS_N` / `SERVER_GE_N` / `SERVER_LE_N` preprocessor symbols instead; `GameVersion` is for runtime checks.

## Features: `GameFeature` and `VersionSupport`

```csharp
using LegacyLab.API.Enums;
using LegacyLab.API.Features;

if (VersionSupport.IsSupported(GameFeature.RespawnTokens))
    Respawn.GrantTokens(Team.FoundationForces, 1f);
else if (VersionSupport.IsSupported(GameFeature.RespawnTickets))
    Respawn.GrantTickets(Team.FoundationForces, 5);

ConsoleLogger.Info($"Stamina works on {VersionSupport.GetRange(GameFeature.Stamina)}"); // "v10+"
```

| Feature | Versions | Covers |
| :--- | :---: | :--- |
| `RemoteAdminGroups` | `v6+` | `RemoteAdminGroups`, `Player.Group` |
| `ReservedSlots` | `v7+` | `ReservedSlots` |
| `ReservedSlotCapacity` | `v9+` | setting `ReservedSlots.Capacity` (v7–v8 use the `reserved_slots` config) |
| `Generators` | `v8+` | `Generator` |
| `Blackout` | `v8+` | `Map.Blackout` (v8: Heavy Containment only) |
| `FacilityBlackout` | `v9+` | `Map.Blackout` of the whole facility |
| `ZoneBlackout` | `v10+` | `Map.Blackout` of one zone other than Heavy Containment |
| `RoomLights` | `v10+` | `Room.LightsEnabled`, `Room.Blackout`, `Map.SetLightsEnabled` |
| `LightIntensity` | `v10`–`v12` | `Room.LightIntensity`, `Map.SetLightIntensity` |
| `LightColor` | `v11+` | `Room.SetLightColor`, `Map.SetLightColor`, `ResetLightColor` |
| `ArtificialHealth` | `v9+` | `Player.ArtificialHealth` and related methods |
| `StatusEffects` | `v9+` | `Player.GetEffect`, `StatusEffect` |
| `EffectDurations` | `v10+` | `StatusEffect` durations |
| `Stamina` | `v10+` | `Player.Stamina` |
| `RespawnTickets` | `v10`–`v11`, `v14+` (main waves' respawn tokens) | `Respawn.GetTickets` / `GrantTickets` / `SetTickets` |
| `RespawnTokens` | `v12`–`v13` | `Respawn.GetTokens` / `GrantTokens` / `RemoveTokens` / `ResetTokens` |
| `RespawnDominance` | `v12`–`v13` | `Respawn.GetDominance` / `ForceDominance` / `DominatingTeam` |
| `Dummies` | `v13+` | `Dummy` (other versions are planned) |
| `SpectatedPlayer` | `v11+` | `Player.SpectatedPlayer` |

`VersionSupport` members:

| Member | Description |
| :--- | :--- |
| `IsSupported(GameFeature)` / `GetRange(GameFeature)` | Whether the running version has a feature / which versions do. |
| `IsSupported(MemberInfo)` / `GetRange(MemberInfo)` | The same for any event, member or type marked with `[SupportedVersions]` (unmarked members inherit from their type, otherwise they work everywhere). |
| `GetSupportedFeatures()` / `GetUnsupportedFeatures()` | Lists of `GameFeature`. |
| `Require(feature, what)` | `IsSupported`, logging the warning when it is not. |
| `Report(feature, what)` / `Report(what, range, note)` | Logs the "not supported" warning once per `what` and returns `false`. |
| `WarningsEnabled` | Set to `false` to silence feature warnings. |
| `EventWarningsEnabled` | Set to `false` to silence the event warnings below for every plugin (or override `EventModule.WarnUnsupportedEvents` per module). |

The older flags (`Player.SupportsStamina`, `Respawn.SupportsTokens`, `Dummy.IsSupported`, `ReservedSlots.IsSupported`, …) remain and read from `VersionSupport`.

## Events

Version-limited events in the `*Events` classes carry `[SupportedVersions]`; the version column of the [Events Reference](Events.md) shows the same ranges. When an `EventModule` (or any handler passed to `EventManager.RegisterHandler`) handles an event the running version never raises, LegacyLab logs it once per event:

```
[LegacyLab] [WARN] MyPlugin.MyEvents.OnPlayerFlashed handles PlayerEvents.PlayerFlashed, which is never raised on this game version (v9; raised on v11+).
```

The handler is still bound. The warning appears once per event and plugin. A module meant for many versions turns it off for itself:

```csharp
public class MyEvents : EventModule
{
    protected override bool WarnUnsupportedEvents => false;
}
```

`VersionSupport.EventWarningsEnabled = false` turns it off for every plugin (set it in `OnEnabled`, which runs before modules are registered). To check an event yourself:

```csharp
bool flashes = VersionSupport.IsSupported(typeof(PlayerEvents).GetEvent(nameof(PlayerEvents.PlayerFlashed)));
```

## Your own features

`VersionRange` and `[SupportedVersions]` are public, so plugins can describe their own version-limited code the same way:

```csharp
[SupportedVersions(11, Note = "older versions have no lever")]
public static void PullLever() { … }

if (!VersionSupport.IsSupported(typeof(MyApi).GetMethod(nameof(MyApi.PullLever))))
    VersionSupport.Report("MyApi.PullLever", VersionRange.From(11));
```

`VersionRange` is built with `From(min)`, `Until(max)`, `Between(min, max)`, `Only(v)`, `All`, `None`, and changed with `Without(versions)` / `Or(range)`. Its `ToString()` gives the format used in all LegacyLab logs: `all`, `v9+`, `v10-v12`, `v13`, `v5, v7+`.
