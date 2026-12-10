# LegacyLab

**LegacyLab** is a unified, multi-version plugin framework and API for **SCP: Secret Laboratory** dedicated servers. It targets **10 major game versions (`v5` through `v14`)** from a single codebase using MSBuild conditional properties, automatic assembly publicizing, and C# preprocessor symbols (`SERVER_IS_N`, `SERVER_GE_N`, `SERVER_LE_N`).

> LegacyLab was previously named **MistakenLab**. See [Migrating from MistakenLab](#3-migrating-from-mistakenlab).

**Documentation:** [Events reference](docs/Events.md) (every event, its supported versions and caveats) ·
[Scheduler](docs/Timing.md) (delayed/periodic tasks and coroutines) ·
[Commands](docs/Commands.md) (`[Command]` attribute commands and game-command hooks) ·
[In-game testing](docs/Testing.md) (ExamplePlugin test scenarios and verification status).

---

## Project Structure

| Project | Description |
| :--- | :--- |
| **`LegacyLab.API`** | Core plugin loader, YAML configuration manager, Harmony event system, Remote Admin command hooks, version-agnostic smart enums, networking/desync helpers (`NetworkHelper`), and high-level wrappers (`Player`, `Server`, `Round`, `Respawn`, `Cassie`, `Warhead`, `Decontamination`, `Intercom`, `Scp914`, `Door`, `Elevator`, `TeslaGate`, `Locker`, `Generator`, `Ragdoll`, `Item`, `Pickup`, `Map`, `Room`, `RelativePosition`). |
| **`LegacyLab.Bootstrap`** | Lightweight bootstrapper injected into `ServerConsole.Start`. Initializes the `%AppData%/LegacyLab/global` directory structure, preloads `0Harmony.dll` and `LegacyLab.API.dll`, migrates a pre-rebrand `%AppData%/MistakenLab` directory, and starts the loader. |
| **`LegacyLab.Patcher`** | `dnlib`-based IL patcher executed automatically during the `LegacyLab.Bootstrap` post-build step to inject `Bootstrap.Load()` into `Assembly-CSharp.dll`. |
| **`LegacyLab.ExamplePlugin`** | Reference plugin showcasing configuration, `EventModule` & static event handlers, wrapper APIs, and custom Remote Admin test commands. |
| **`LegacyLab.Template`** | `dotnet new` plugin template (`llplugin`) supporting multi-version compilation against `LegacyLab.API.v{Version}` NuGet packages. |

---

## Supported Game Versions (`v5` – `v14`)

LegacyLab compiles against version-specific reference assemblies in `deps\v{MajorVersion}\` and outputs isolated build artifacts to `bin\{Configuration}\v{MajorVersion}\`.

| Version | Target Framework | Networking | Define Constant | Build Status | Key Version Notes |
| :---: | :---: | :---: | :---: | :---: | :--- |
| **v5** (5.1.1) | `net35` | UNet | `SERVER_IS_5` | ✅ Passing | Legacy Mono .NET 3.5 runtime, `Init()` coroutine, 3-arg `HitInfo`, legacy `Pickup.inv` & `QueryProcessor.playerID`. |
| **v6** (6.2.0) | `net472` | UNet | `SERVER_IS_6` | ✅ Passing | Upgraded to .NET 4.7.2, MEC `_Init()` coroutine, 4-arg `HitInfo`, software `GodMode` & `BypassMode` patches. |
| **v7** | `net35` | UNet | `SERVER_IS_7` | ✅ Passing | Native `CharacterClassManager.GodMode` & `ServerRoles.BypassMode`, `Scp079PlayerScript` introduced. |
| **v8** | `net472` | UNet | `SERVER_IS_8` | ✅ Passing | `DecontaminationLCZ` controller introduced (`v8`–`v9`), weapon attachment modifiers array on `PickupInfo`. |
| **v9** | `net472` | Mirror | `SERVER_IS_9` | ✅ Passing | Transition from UNet to **Mirror** (supports network `localScale` sync via `SendSpawnMessage`), `Pickup.IsLocked`. |
| **v10** | `net472` | Mirror | `SERVER_IS_10` | ✅ Passing | `ReferenceHub` architecture, `PlayerMovementSync`, `DoorVariant` system (`Interactables.Interobjects`), `LightContainmentZoneDecontamination`. |
| **v11** | `net472` | Mirror | `SERVER_IS_11` | ✅ Passing | New `InventorySystem` (`ItemBase` / `ItemPickupBase`), `PlayerStatsSystem` (`HealthStat` / `DamageHandlerBase`), `CommandSystem.Core` RA processor. |
| **v12** | `net48` | Mirror | `SERVER_IS_12` | ✅ Passing | Upgraded to .NET 4.8, `PlayerRoles` (`PlayerRoleManager`), `FirstPersonMovementModule` (`FpcExtensionMethods`), `VoiceChatMuteFlags`. |
| **v13** (13.5.1) | `net48` | Mirror | `SERVER_IS_13` | ✅ Passing | `ServerRoles.GetColoredRoleString()` removal, `FirearmBasicMessagesHandler`, updated `Pickup.Position`/`Rotation` properties. |
| **v14** (14.2.9) | `net48` | Mirror | `SERVER_IS_14` | ✅ Passing | LabApi replaces PluginAPI, wave-based respawns (`WaveManager`), firearm modules (`MagazineModule`, `ShotBacktrackData`), new Cassie, `ElevatorChamber.ServerInteract`. Built against 14.2.9; earlier 14.x builds are untested. |

---

## How to Build

### 1. Build All Supported Versions (`build.ps1`)
Use the included PowerShell build script to build `Patcher`, `API`, `ExamplePlugin`, and `Bootstrap` (including IL patching of `Assembly-CSharp.dll`) across all versions:

```powershell
# Build all versions (v5 through v14) in Debug mode
.\build.ps1

# Build specific versions
.\build.ps1 -Versions 5, 11, 13

# Build in Release mode without ExamplePlugin
.\build.ps1 -Configuration Release -SkipExample

# Build and pack LegacyLab.API packages and LegacyLab.Template to local NuGet repo
.\build.ps1 -Pack
```

> **Note:** `build.ps1` automatically clears `obj/` directories between versions to prevent MSBuild cache collisions when switching between `net35`, `net472`, and `net48`.

### 2. In Rider / Visual Studio (IDE)
In [`LegacyLab.props`](./LegacyLab.props), set `<MajorVersion>` to the version you want active in the IDE:

```xml
<MajorVersion Condition="$(MajorVersion) == ''">13</MajorVersion>
```

Reload the project in your IDE to switch target frameworks, reference assemblies, and active `#if` preprocessor blocks.

### 3. Single-Version CLI Build
Pass `-p:MajorVersion=<Version>` to `dotnet build`:

```powershell
dotnet build LegacyLab.API/LegacyLab.API.csproj -p:MajorVersion=13
dotnet build LegacyLab.ExamplePlugin/LegacyLab.ExamplePlugin.csproj -p:MajorVersion=13
```

### 4. Writing Version-Specific Code
Every build defines three families of symbols for the selected `MajorVersion` (see [`LegacyLab.GameVersion.props`](./LegacyLab.API/build/LegacyLab.GameVersion.props)); the same symbols are available to plugins through the `LegacyLab.API.v{N}` package:

| Symbol | Meaning | Example |
| :--- | :--- | :--- |
| `SERVER_IS_N` | exactly version `N` | `#if SERVER_IS_6` |
| `SERVER_GE_N` | version `N` or newer | `#if SERVER_GE_9` (Mirror) |
| `SERVER_LE_N` | version `N` or older | `#if SERVER_LE_8` (UNet) |

Combine them for ranges, e.g. `#if SERVER_GE_10 && SERVER_LE_11`. Prefer range symbols over long `SERVER_IS_a || SERVER_IS_b || ...` chains.

### 5. Running the Patcher Manually
The Bootstrap build patches `deps/v{N}/Assembly-CSharp.dll` automatically. To patch another assembly (e.g. a server install):

```powershell
dotnet LegacyLab.Patcher/bin/Debug/LegacyLab.Patcher.dll <Assembly-CSharp.dll> [LegacyLab.Bootstrap.dll] [output.dll]
```

Without arguments the patcher asks for the input path interactively.

---

## Server Installation & Runtime Directories

### 1. Install the Patched Server Assembly
After building for your target version `v{X}`, copy the patched `Assembly-CSharp.dll` from:
```text
bin/<Configuration>/v<MajorVersion>/Assembly-CSharp.dll
```
into your server's `SCPSL_Data/Managed/Assembly-CSharp.dll` (backing up the original file first).

### 2. Runtime Directory Layout
On startup, `LegacyLab.Bootstrap` initializes the following directory structure under `%AppData%\LegacyLab` (Windows) or `~/.config/LegacyLab` (Linux):

```text
LegacyLab/
└── global/
    ├── permissions.yml        # LegacyLab permission groups (see Permissions)
    ├── dependencies/          # Required core & third-party libraries
    │   ├── LegacyLab.API.dll
    │   └── 0Harmony.dll
    ├── plugins/               # Place plugin .dll files here
    │   └── LegacyLab.ExamplePlugin.dll
    └── configs/               # Auto-generated plugin YAML configurations
        └── ExamplePlugin.yml
```

### 3. Migrating from MistakenLab
On first start, if `%AppData%/MistakenLab` exists and `%AppData%/LegacyLab` does not, the Bootstrap moves the old directory to the new location, keeping configs and plugins. After that:

1. Replace `MistakenLab.API.dll` in `global/dependencies/` with `LegacyLab.API.dll` (the Bootstrap logs which core files are missing).
2. Rebuild plugins against `LegacyLab.API` - namespaces changed from `MistakenLab.*` to `LegacyLab.*`, and the NuGet packages are now `LegacyLab.API.v{N}` / `LegacyLab.Template` (`dotnet new llplugin`).

---

## Creating a Plugin (Quickstart)

### Using the `dotnet new` Template (Recommended)

1. **Build and pack local packages** (creates `LegacyLab.API.v*` and `LegacyLab.Template` packages in your local repository and registers the `LegacyLab-Local` source):
```powershell
.\build.ps1 -Pack
```

2. **Install the template**:
```powershell
dotnet new install LegacyLab.Template
# Or install directly from the local source directory without packing:
# dotnet new install ./LegacyLab.Template
```

3. **Create a new plugin project**:
```powershell
dotnet new llplugin -n MyPlugin --Author "YourName" --GameVersion 13
```

4. **Build the plugin**:
```powershell
dotnet build MyPlugin
```
> The plugin automatically multi-targets all specified `<SupportedGameVersions>` (default: `11;12;13`) and outputs isolated build artifacts to `bin/<Configuration>/v<MajorVersion>/`.

---

### Manual Setup

Plugins reference `LegacyLab.API.dll` (or `LegacyLab.API.v{Version}` NuGet package) and inherit from `Plugin<TConfig>` (or `Plugin` if no configuration file is needed).

### 1. Define a Configuration Class
```csharp
using System.ComponentModel;

namespace MyPlugin;

public class MyConfig
{
    [Description("Whether the plugin is enabled.")]
    public bool IsEnabled { get; set; } = true;

    [Description("Broadcast message shown when a player joins.")]
    public string WelcomeMessage { get; set; } = "<color=cyan>Welcome to the server!</color>";
}
```

### Configs & YAML

Configs are stored in `global/configs/<ConfigName>` (default `<Name>.yml`) and read with LegacyLab's own `Yaml` serializer (`LegacyLab.API.Loader.Yaml`), which behaves the same on every game version (YamlDotNet does not work on 5.1.1) and reads files written by YamlDotNet unchanged:

- Public properties (and fields) are written in snake_case and declaration order; `[Description]` becomes a `#` comment above the option. Reading also accepts PascalCase keys.
- Multi-line strings are written as literal blocks, which makes texts such as hints easy to edit:
  ```yaml
  # Hint shown when a player joins.
  welcome_hint: |
    <size=30><color=yellow>Welcome!</color></size>
    Read the rules: <b>.rules</b>
  ```
  Folded blocks (`>`), `|-` / `|+`, quoted strings with `
` escapes, `[a, b]` / `{a: 1}` and lists of objects are supported too.
- Supported values: strings, numbers (invariant culture), booleans, enums, nullables, `DateTime`/`TimeSpan`/`Guid`, arrays, lists, sets, dictionaries, nested classes and structs (e.g. `Vector3`). Missing options keep their defaults, unknown keys are ignored, and invalid values keep their defaults with a warning in the console.
- After loading, the file is rewritten (adding new options and comments) only if its content changed; a file that cannot be parsed is left untouched and the defaults are used.
- Plugins can use the same serializer for their own files: `Yaml.Serialize(obj)`, `Yaml.Deserialize<T>(text)`, `Yaml.Populate(text, obj)`.

### 2. Create the Main Plugin Class
```csharp
using System;
using LegacyLab.API.Features;
using LegacyLab.API.Features.Wrappers;
using LegacyLab.API.Loader.Plugin;

namespace MyPlugin;

public class MyPlugin : Plugin<MyConfig>
{
    public override string Author => "YourName";
    public override string Name => "MyPlugin";
    public override string Description => "Example LegacyLab plugin";
    public override Version Version => new Version(1, 0, 0);
    public override bool IsEnabled => Config.IsEnabled;

    public override void OnEnabled()
    {
        ConsoleLogger.Info($"{Name} v{Version} enabled!");

        // Register a custom Remote Admin command: HELLO [playerId]
        Server.RegisterRaCommand("HELLO", ctx =>
        {
            Player target = ctx.Targets.Count > 0 ? ctx.Targets[0] : ctx.Sender;
            if (target == null)
            {
                ctx.Reply("No target player found.", false);
                return;
            }

            target.Broadcast("Hello from Remote Admin!", 5);
            ctx.Reply($"Sent greeting to {target.Nickname} ({target.Id}).", true);
        });
    }

    public override void OnDisabled()
    {
        Server.UnregisterRaCommand("HELLO");
        ConsoleLogger.Info($"{Name} disabled!");
    }
}
```

### 3. Handle Events
You can subscribe to events in two ways:

#### Option A: `EventModule` (Auto-Registered)
Any class in your plugin assembly inheriting from `EventModule` is automatically instantiated and registered when `AutoRegisterModules` is `true` (default):

```csharp
using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.EventArgs.Round;

namespace MyPlugin;

public class MyEvents : EventModule
{
    public override void OnPlayerJoined(PlayerJoinedEventArgs ev)
    {
        ev.Player.Broadcast("<color=lime>Welcome!</color>", 5);
    }

    public override void OnRoundStarted(RoundStartedEventArgs ev)
    {
        Server.Broadcast("The round has started!", 5);
    }

    public override void OnInteractingDoor(InteractingDoorEventArgs ev)
    {
        // Cancel door interaction or override permissions
        // ev.IsAllowed = false;
    }
}
```

#### Option B: Static Event Subscriptions
Subscribe directly to `ServerEvents`, `RoundEvents`, `PlayerEvents`, `WarheadEvents`, `DecontaminationEvents`, `IntercomEvents`, `Scp914Events`, `MapEvents`, or `ScpEvents`:

```csharp
PlayerEvents.PlayerJoined += OnPlayerJoined;
WarheadEvents.Starting += OnWarheadStarting;
DecontaminationEvents.Decontaminating += OnDecontaminating;
Scp914Events.UpgradingPickup += OnScp914UpgradingPickup;
```

---

## API Features & Wrappers Overview

### Version support (`LegacyLab.API.Features`)

- `GameVersion`: `Major` (5-14, the version this build targets), `Full` (game version string), `Is`, `IsAtLeast`, `IsAtMost`, `IsBetween`.
- `VersionSupport`: `IsSupported(GameFeature)` / `GetRange(GameFeature)` for version-limited wrapper features, `IsSupported(MemberInfo)` / `GetRange(MemberInfo)` for events and members marked `[SupportedVersions]`, `GetSupportedFeatures()`, `GetUnsupportedFeatures()`, `Require(feature)`, `Report(...)`, `WarningsEnabled`, `EventWarningsEnabled`. Setters and actions that need a missing feature do nothing and log one warning per feature; getters return a default (0, `null`, `false`) quietly. An `EventModule` that handles an event the running version never raises gets one warning per event.
- `VersionRange` (`v9+`, `v10-v12`, `v5, v7+`) and `[SupportedVersions(min, max)]` can be used by plugins for their own features. The old `Supports*` / `IsSupported` flags remain and use `VersionSupport`. Full list of features: [Version Support](docs/VersionSupport.md).

### Wrappers (`LegacyLab.API.Features.Wrappers`)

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
  - **Communication**: `Broadcast(string, ushort, bool)`, `ShowHint(string, float)`, `Hud` (see [HUD](#hud-hint-framework)), `ClearBroadcasts()`, `SendConsoleMessage(string, string)`.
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
- **`RelativePosition` (`LegacyLab.API.Features`)**:
  - Represents spatial coordinates relative to a facility room or room type (`RelativePosition(Room, offset)`, `RelativePosition(RoomType, offset)`, `RelativePosition(Vector3)`).
  - Automatically translates to world `Vector3` coordinates across any procedural seed and layout. Valid across round restarts and plugin static initializers.
- **`NetworkHelper` (`LegacyLab.API.Features`)**:
  - Cross-version low-level networking utilities supporting both **UNet (`v5`–`v8`)** and **Mirror (`v9`–`v14`)**:
  - `SendDestroyMessage(NetworkIdentity, Player/IEnumerable<Player>)` — destroys a networked object on specific client(s) while keeping it spawned on the server.
  - `SendSpawnMessage(NetworkIdentity, Player/IEnumerable<Player>)` / `ResyncNetworkIdentity(NetworkIdentity, Player)` — spawns or refreshes a networked object (including `transform.localScale` and initial `SyncVar` state) for specific client(s).
  - `SendFakeSyncVars(NetworkIdentity, NetworkBehaviour, Action applyFakeState, Action restoreRealState, Player/IEnumerable<Player>)` — sends spoofed `SyncVar` values to targeted client(s) and immediately restores server state and clears dirty bits (`ClearAllDirtyBits()`).

### Version-Agnostic Smart Enums (`LegacyLab.API.Enums`)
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

## Available Events

Full reference with properties, supported versions and caveats: **[docs/Events.md](docs/Events.md)**.
An exception in one handler is logged with the plugin's name and does not stop other handlers or the game.

Events not available on every version: `PlayerSpawning` (v6+), `PlayerGroupChanging`/`PlayerGroupChanged` (v6+), `PlayerMuting`/`PlayerUnmuting` (v7+), `PlayerCheckingReservedSlot` (v7+), `PlayerReporting` (v8+), `PlayerPreAuthenticating` (v9+),
`PlayerConsoleCommandExecuting`, `InteractingGenerator` and `GeneratorActivated` (v8+), `PlayerCancelledUsingItem` (v9+), `PlayerUsingCoin`/`PlayerUsedCoin` (v11+), `PlayerCancelledThrowingItem` and
`PlayerChangedSpectatedPlayer` and `PlayerFlashed` (v11+), `TriggeringTesla` (not v6).
What cancelling `ExplodingGrenade` stops differs per version (see the reference).

| Category | Events |
| :--- | :--- |
| **`ServerEvents`** | `WaitingForPlayers`, `RemoteAdminCommandExecuting` *(cancellable, custom reply)*, `ConsoleCommandExecuting` *(cancellable, custom reply)*, `BanIssuing` *(cancellable, modifiable `Reason`/`ExpiresAt`; every ban record incl. offline bans)*, `BanIssued`, `BanRevoking` *(cancellable)*, `BanRevoked` |
| **`RoundEvents`** | `WaitingForPlayers`, `Starting`, `Started`, `Ending` *(cancellable)*, `Ended`, `Restarting`, `RespawningTeam` *(cancellable, modifiable `Team`)* |
| **`PlayerEvents`** | `PlayerJoined`, `PlayerLeft`, `PlayerHurting` *(cancellable, modifiable `Amount`)*, `PlayerHurt`, `PlayerDying` *(cancellable)*, `PlayerDied`, `PlayerChangingRole` *(cancellable, modifiable `NewRole`)*, `PlayerChangedRole`, `PlayerSpawning` *(modifiable `Position`)*, `PlayerChangedSpectatedPlayer`, `PlayerEscaping` *(cancellable, modifiable `NewRole`)*, `PlayerEscaped`, `PlayerHandcuffing` *(cancellable)*, `PlayerUncuffing` *(cancellable unless automatic)*, `PlayerSpawningRagdoll` *(cancellable)*, `PlayerFlashed` *(cancellable per player)*, `PlayerPreAuthenticating` *(rejectable with a custom reason)*, `PlayerBanning` *(cancellable)*, `PlayerBanned`, `PlayerKicking` *(cancellable, modifiable `Reason`)*, `PlayerKicked`, `PlayerGroupChanging` *(cancellable, modifiable `NewGroup`)*, `PlayerGroupChanged`, `PlayerCheckingReservedSlot` *(modifiable `HasReservedSlot`)*, `PlayerReporting` *(cancellable, modifiable `Reason`)*, `PlayerMuting` *(cancellable)*, `PlayerMuted`, `PlayerUnmuting` *(cancellable)*, `PlayerUnmuted`, `PlayerConsoleCommandExecuting` *(cancellable, custom reply)*, `PlayerDroppingItem` *(cancellable)*, `PlayerPickingUpItem` *(cancellable)*, `PlayerChangingItem` *(cancellable)*, `PlayerShooting` *(cancellable, includes packet telemetry: `SourcePosition`, `TargetPosition`, `Direction`, `Hitbox`, `Distance`, `AngleToTarget`, `ClaimedPositionDesync`)*, `PlayerReloadingWeapon` *(cancellable)*, `PlayerUsingItem` *(cancellable)*, `PlayerUsedItem`, `PlayerCancelledUsingItem`, `PlayerUsingCoin` *(cancellable, modifiable `IsTails`)*, `PlayerUsedCoin`, `PlayerThrowingItem` *(cancellable)*, `PlayerThrownItem`, `PlayerCancelledThrowingItem`, `InteractingDoor` *(cancellable)*, `InteractedDoor`, `InteractingElevator` *(cancellable)*, `InteractedElevator`, `TriggeringTesla` *(cancellable)*, `InteractingLocker` *(cancellable)*, `InteractingGenerator` *(cancellable)*, `EnteringPocketDimension` *(cancellable)*, `EscapingPocketDimension` *(cancellable, v6+)*, `FailingEscapePocketDimension` *(cancellable, v6+)*, `TransmittingPosition` *(zero-alloc Server→Client position/visibility hook)*, `SyncingPosition` *(zero-alloc Client→Server movement, speed & rotation telemetry hook, cancellable)* |
| **`WarheadEvents`** | `Starting` *(cancellable)*, `Started`, `Stopping` *(cancellable)*, `Stopped`, `Detonating` *(cancellable)*, `Detonated`, `ChangingLever` *(cancellable)*, `ChangingButton` *(cancellable)* |
| **`DecontaminationEvents`** | `Announcing` *(cancellable)*, `Decontaminating` *(cancellable)*, `Decontaminated` |
| **`IntercomEvents`** | `Speaking` *(cancellable)*, `SpeechEnded` |
| **`Scp914Events`** | `Activating` *(cancellable, modifiable `KnobSetting`)*, `Activated`, `ChangingKnobSetting` *(cancellable, modifiable `KnobSetting`)*, `ChangedKnobSetting`, `Upgrading` *(cancellable, modifiable `KnobSetting`, `Mode`, `MoveVector`)*, `UpgradingPickup` *(cancellable, modifiable `OutputPosition`, `KnobSetting`, `IsOutputOverridden`)*, `UpgradingPlayer` *(cancellable, modifiable `OutputPosition`, `UpgradeItems`, `HeldOnly`, `KnobSetting`)*, `UpgradingInventoryItem` *(cancellable, modifiable `KnobSetting`, `IsOutputOverridden`)* |
| **`MapEvents`** | `ExplodingGrenade` *(cancellable; effect differs per version)*, `GeneratorActivated` |
| **`ScpEvents`** | `Scp049Reviving` *(cancellable)*, `Scp096Enraging` *(cancellable)*, `Scp096RageEnded`, `Scp106Containing` *(cancellable, v5–v11)*, SCP-079 (v8+): `Scp079GainingExperience`, `Scp079GainingLevel`, `Scp079InteractingDoor`, `Scp079LockingDoor`, `Scp079InteractingTesla`, `Scp079InteractingElevator`, `Scp079LockingDown`, `Scp079UsingSpeaker` *(v8–v11)* (all cancellable); abilities (cancellable): `Scp106CreatingPortal` *(v5–v11)*, `Scp106Teleporting` *(v6–v11)*, `Scp106UsingHuntersAtlas`, `Scp106Stalking` *(v12+)*, `Scp096AddingTarget`, `Scp096Charging`, `Scp096PryingGate` *(v10+)*, `Scp173PlacingTantrum`, `Scp173UsingBreakneck`, `Scp173Blinking` *(v11+)*, `Scp939PlacingAmnesticCloud`, `Scp939Lunging`, `Scp049UsingSense`, `Scp049UsingCall` *(v12+)* |

---

## Networking & Desync Examples

### 1. Per-Observer Desync (Visibility, Fake Appearance, Ghost Pickups, Fake Doors)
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

---

## Commands

Own commands: put `[Command]` on a `void Method(CommandContext ctx)` — registered automatically, for Remote Admin, the server console and/or the player console, with permissions and aliases. Intercepting the game's own Remote Admin commands: `Hooks.Register`. Full guide: **[docs/Commands.md](docs/Commands.md)**.

```csharp
[Command("heal", CommandType.RemoteAdmin | CommandType.ServerConsole, Permission = "myplugin.heal", Usage = "<players>")]
public static void Heal(CommandContext ctx)
{
    foreach (Player player in ctx.GetPlayers(0)) player.Heal();
    ctx.Reply("Done!");
}
```

---

## Scheduler (Timing)

`LegacyLab.API.Features.Timing` runs code later on the main thread, identically on every version. Full guide: **[docs/Timing.md](docs/Timing.md)**.

```csharp
Timing.CallDelayed(5f, () => Server.Broadcast("Five seconds later!", 3));
ScheduledTask task = Timing.CallPeriodically(1f, UpdateScoreboard);   // task.Cancel() to stop
Timing.RunCoroutine(Countdown());                                    // IEnumerator<float>: yield return seconds
Timing.RunOnMainThread(() => ...);                                   // from any thread
```

Tasks are cancelled on round restart (unless `cancelOnRoundRestart: false`) and when their plugin is disabled; exceptions are logged with the plugin's name.

---

## Permissions

SCP:SL has no per-command permissions on **v5** (Remote Admin access is all-or-nothing), and plugin commands are not covered by the game's `PlayerPermissions` on any version. `LegacyLab.API.Features.Permissions` adds one permission system that works the same on `v5` – `v13`, configured in `%AppData%/LegacyLab/global/permissions.yml` (created with comments on first start):

```yaml
default_group: default
remote_admin_group: admin        # players logged in to RA (the only option on v5)

members:
  76561198000000000@steam: owner # bare SteamID64 values also match on old versions

groups:
  default:
    permissions: []
  admin:
    inherits: [default]
    permissions:
      - legacylab.*
      - -legacylab.permissions   # "-" denies
  owner:
    inherits: [admin]
    permissions: ['*']
```

- **Group resolution:** a registered `IPermissionProvider` naming a group → `members` → the player's Remote Admin group (v6+: the `config_remoteadmin` key, or the name given to `RemoteAdminGroups.Create`, when a group with the same name exists) → `remote_admin_group` for players with RA access → `default_group`.
- **Extra sources:** `Permissions.RegisterProvider(provider)` adds a source next to the file (e.g. ranks from a database). `IPermissionProvider.HasPermission(player, node)` returns `true`/`false` to decide or `null` to defer; `GetGroupName(player)` returns a `permissions.yml` group or `null`. Providers are asked newest first, survive `PERMS reload`, and are removed with `UnregisterProvider`.
- **Nodes:** `myplugin.kick`; `myplugin.*` matches the node and everything below it; `*` matches all; a leading `-` denies. Inherited entries come first and the last matching entry wins. The server console has every permission.
- **API:** `player.HasPermission("myplugin.kick")`, `player.PermissionGroup`, `player.RemoteAdminGroup`, `player.HasRemoteAdminAccess`, `Permissions.Has(player, node)`, `Permissions.Reload()`.
- **Commands:** pass `permission:` to `Hooks.Register(...)` and senders without it are refused before your handler runs. `PERMS <reload|groups|group [id]|check <id> <node>>` manages the file (requires `legacylab.permissions`).
- The file is read with the same `Yaml` serializer as plugin configs (see [Configs & YAML](#configs--yaml)).

---

## HUD (Hint Framework)

The game shows only **one hint (or broadcast) at a time**, so plugins overwrite each other. `LegacyLab.API.Features.Hud` gives every player a **HUD** that combines elements from all plugins into that single message. How it is drawn depends on `PlayerHud.Mode`:

| Mode | Versions | Behaviour |
| :--- | :--- | :--- |
| `Hint` | v10 – v13 | Full HUD through the hint system: elements are positioned freely (`X`, `Y`, alignment), full TextMeshPro rich text. |
| `Broadcast` | v8 – v9 | Drawn in the broadcast area: at most `PlayerHud.BroadcastMaxLines` (3) centered lines, only `<b>`, `<i>`, `<size>`, `<color>` (other tags are stripped). Elements are taken from the top (lowest `Y`); elements with the same `Y` share lines in Left / Center / Right order; `X` and exact positions are ignored. Broadcasts are re-sent only on change (at most every `BroadcastMinUpdateInterval`, 1 s) because the client logs each one to its console. |
| `None` | v5 – v7 | Nothing is drawn (the game has no per-player on-screen text); elements can still be managed so plugin code stays version-independent. |

```csharp
using LegacyLab.API.Features.Hud;

// Static element. Elements with the same Id replace each other - prefix ids with your plugin name.
TextHintElement objective = new("Escape the facility") { Id = "MyPlugin.Objective", Y = 150, Alignment = HintAlignment.Left, X = 20 };
player.Hud.Add(objective);
objective.Text = "Find a keycard";        // property changes redraw automatically

// Temporary element: removed after 5 seconds.
player.Hud.Show(new TextHintElement("<color=red>Warhead armed!</color>") { Y = 300, FontSize = 32 }, 5f);

// Per-player text, refreshed every 0.5 s. Return null to hide it for a player.
player.Hud.Add(new DynamicHintElement(p => $"HP: {p.Health:0}", 0.5f) { Id = "MyPlugin.Hp", Y = 1000, VerticalAlign = HintVerticalAlign.Bottom });

// Shown on every player's HUD, including players who join later.
PlayerHud.Global.Add(new TextHintElement("discord.gg/example") { Id = "MyPlugin.Ad", Y = 40, FontSize = 18 });

player.Hud.Remove("MyPlugin.Objective");
player.Hud.Clear();
```

| Concept | Details |
| :--- | :--- |
| **Coordinates** | `Y` from `0` (top) to `1080` (bottom), roughly pixels on a 1080p screen; the game's default hint line sits at `700`. `VerticalAlign` chooses whether `Y` is the element's top, middle or bottom. `Alignment = Left/Right` puts the element at that **screen edge** (using each player's aspect ratio, `Player.AspectRatio`) and `X` is the distance from the edge; for `Center`, `X` shifts the element horizontally. |
| **Elements** | `TextHintElement` (same text for everyone), `DynamicHintElement` (callback per player with `UpdateInterval`), or derive from `HintElement` and override `GetText(Player)`. Rich text is supported; close tags inside the element. |
| **Containers** | `player.Hud` (one player) and `PlayerHud.Global` (everyone) share the same API: `Add`, `Show(element, seconds)`, `Remove(element/id)`, `Get`, `TryGet<T>`, `Contains`, `Clear`. One element may be on several HUDs. |
| **Sending** | Changes are batched per frame and only sent when the combined text changes. Hint mode: at most every `PlayerHud.MinUpdateInterval` (0.1 s), re-sent unchanged every `PlayerHud.KeepAliveInterval` (10 s). Broadcast mode: one 300 s broadcast replacing the client's queue, at most every `BroadcastMinUpdateInterval` (1 s), refreshed every 240 s. |
| **Compatibility** | Messages from the game, other plugins, `Player.ShowHint` and `Player.Broadcast` are merged into the HUD while it has visible elements, and shown natively otherwise. **Hint mode:** text hints are drawn at `PlayerHud.GameHintY`; non-text game hints (e.g. translated item hints) temporarily take over the screen and the HUD is redrawn when they expire. **Broadcast mode:** broadcasts (targeted and global) are queued like on the client and occupy the first lines for their duration; clear requests only clear that queue. Disable with `PlayerHud.InterceptGameMessages = false`. |

**How it works (hint mode):** each line is emitted as `<line-height=0.001><voffset=V>text</voffset>` with `V = 700 - lineBottom`, so lines are positioned absolutely and do not push each other; placeholders at `voffset=±1000` keep the text block (and thus every element) in place whatever else is visible. Line height is `1.117 * fontSize + 1.136`; `Y` maps roughly to pixels on a 1080p screen. Left/right elements are moved from the edge of the centered 1200 px hint area to the screen edge by `X - (aspectRatio * 1080 - 1200) / 2`: a `<pos>` before each left line, and a `<space>` plus a transparent character after each right line (the game's TextMeshPro ignores negative margins and trailing whitespace when right-aligning). The game's TextMeshPro (v10 – v13) rejects `line-height=0` and `voffset=-9999` (both are printed literally) and drops hints with offsets around `9999`, so those values are avoided. The approach is modelled on [HintServiceMeow](https://github.com/MedveMarci/HintServiceMeow) and [RueI](https://github.com/pawslee/RueI).

**Diagnostics:** `PlayerHud.GetDiagnostics()` describes the update loop, last render and last send; `ShowRaw(text, seconds)` and `ShowRawSequence(texts, seconds)` bypass the HUD to test what a client displays (`TESTHUD <id> debug|raw|plain|probe` in the ExamplePlugin).

---

## ExamplePlugin Built-In Remote Admin Commands

When `LegacyLab.ExamplePlugin.dll` is loaded, the following Remote Admin commands are available for testing. They are registered with the `[Command]` attribute (see [docs/Commands.md](docs/Commands.md)); only the `GOD` hook uses `Hooks.Register`.
Step-by-step event test scenarios and the per-version verification status are in **[docs/Testing.md](docs/Testing.md)**.
It also answers `lltest` in the server console and `.lltest` / `.lltestfail` in a player console (v8+).

| Command | Usage | Description |
| :--- | :--- | :--- |
| `TESTPLAYER` | `TESTPLAYER <id> <info\|scale\|hp\|god\|bypass\|noclip\|role\|badge\|nick> [Value]` | Tests `Player` properties, flags, scaling, and roles. |
| `TESTROUND` | `TESTROUND <start\|end\|restart\|lock\|unlock\|llock\|lunlock\|status>` | Tests `Round` state, locks, and controls. |
| `TESTRESPAWN` | `TESTRESPAWN <mtf\|chaos\|time\|status> [seconds]` | Tests `Respawn` wave forcing (`SpawnMtf`, `SpawnChaos`) and timer. |
| `TESTCASSIE` | `TESTCASSIE <say\|glitch\|clear\|status> [words]` | Tests `Cassie` announcements, glitchy phrases, and queue clearing. |
| `TESTELEVATOR` | `TESTELEVATOR <use\|lock\|unlock\|status>` | Tests `Elevator` movement, locking, unlocking, and status across the map. |
| `TESTTESLA` | `TESTTESLA <trigger\|burst\|status>` | Tests `TeslaGate` normal and instant bursts across the map. |
| `TESTWARHEAD` | `TESTWARHEAD <start\|stop\|detonate\|lever\|button\|status>` | Tests `Warhead` countdown, lever, button, and locks. |
| `TESTDECONT` | `TESTDECONT <force\|enable\|disable\|status>` | Tests `Decontamination` timer, phases, and instant disable/force. |
| `TESTINTERCOM` | `TESTINTERCOM <reset\|text\|status> [message]` | Tests `Intercom` speaker state, cooldowns, and custom text. |
| `TEST914` | `TEST914 <status\|start\|knob\|mode\|lock\|unlock\|open\|close\|upgradenow\|tpintake\|tpoutput\|recipe> [arg]` | Tests `Scp914` knob settings, upgrade modes, instant upgrades, door control, chamber teleports, and recipe lookups. |
| `LOCKERS` | `LOCKERS <list\|near\|open [chamber\|all]\|close [chamber\|all]>` | Tests `Locker` on the locker nearest to you (5 m). |
| `GENERATORS` | `GENERATORS <list\|open\|close\|unlock\|lock\|activate\|stop\|engage> [near\|all\|index]`, `GENERATORS time <s> [target]` | Tests `Generator` (`v8+`). |
| `RAGDOLLS` | `RAGDOLLS <list\|near\|destroy\|mine\|clear>` | Tests `Ragdoll` listing, owners and removal. |
| `EFFECTS` | `EFFECTS [ids] <list\|active\|enable <effect> [s] [add]\|set <effect> <intensity> [s]\|time <effect> <s> [add]\|disable <effect>\|clear>` | Tests status effects (`v9+`); without ids it targets you. |
| `EXEC` | `EXEC <console\|ra\|thread <console\|ra>> <command>` | Tests `Server.ExecuteCommand` / `ExecuteRemoteAdminCommand` (all versions). |
| `DUMMY` | `DUMMY <spawn [nick] [role]\|list\|destroy <id\|all>\|role <id\|all> <role>\|bring <id\|all>\|info <id>>` | Tests dummies (`v13+`). |
| `TESTDOORS` | `TESTDOORS <open\|close\|lock\|unlock\|count>` | Tests `Door` wrapper queries and actions across the map. |
| `INV` | `INV <id> <list\|give\|mag\|mods\|clear\|drop\|loadout>` | Tests `Player` inventory management, ammo, attachments, and `Item` wrappers. |
| `PICKUP` | `PICKUP [id] <count\|spawn\|scale\|clear>` | Tests `Pickup` spawning, clearing, and scaling. |
| `NOTIFY` / `PBC` | `NOTIFY <Hint\|BC\|Console\|Clear> <Message> <Time>` | Tests global (`NOTIFY`) and per-player (`PBC`) Broadcasts, Hints, and Console messages. |
| `KILLWITH` / `HURTWITH` | `KILLWITH <id> [DamageType\|CustomReason]` | Tests `Player.Kill` and `Player.Hurt` with `DamageType` or custom reasons. |
| `TESTMUTE` | `TESTMUTE <id> <status\|mute\|unmute\|imute\|iunmute> [temp\|persistent]` | Tests normal and intercom mutes across all versions. |
| `TESTMAP` | `TESTMAP <seed\|rooms\|clearpickups\|clearragdolls\|status>` | Tests `Map` seed, room count, and world cleanup (`ClearPickups`, `ClearRagdolls`). |
| `TESTROOM` | `TESTROOM <list\|tp <RoomType>\|info [%player%]\|relpos [%player%]>` | Tests `Room` queries, teleports, and `RelativePosition` local-to-world transformations. |
| `TESTNET` | `TESTNET <id> <hide\|show\|fakeapp\|fakenick\|fakebadge\|fakescale\|ghostpickup\|fakedoor\|resync> [Args]` | Tests per-observer visibility (`HideFrom`/`ShowTo`), appearance/nickname/badge/scale/door desync, ghost pickups (`Pickup.SpawnFor`) and resync. |
| `PERMS` | `PERMS <reload\|groups\|group [id]\|check <id> <node>>` | *(Built into the API.)* Reloads `permissions.yml` and inspects player groups and permissions. Requires `legacylab.permissions`. |
| `TESTHUD` | `TESTHUD <id> <demo\|text\|timed\|dynamic\|global\|gamehint\|remove\|clear\|status> [Text]` | Tests the HUD hint framework: positioned, timed, dynamic and global elements, and merging of plain hints. Requires `exampleplugin.hud`. |
| `EVENTBLOCK` | `EVENTBLOCK <status\|shoot\|reload\|pickup\|drop\|use\|throw\|mute\|hurt\|die\|role\|escape\|elevator\|tesla\|respawn\|914\|ban\|cuff\|uncuff\|ragdoll\|grenade\|flash\|locker\|generator\|racmd\|exception\|all\|clear> [on\|off]` | Toggles cancellation of player, combat, role, item, handcuff, elevator, tesla, respawn, SCP-914, ban and Remote Admin command events; `exception` makes a test handler throw. See [docs/Testing.md](docs/Testing.md#eventblock-reference). |
| `SPAWNPOS` | `SPAWNPOS <id\|clear>` | Moves every spawn to the player's current position (`PlayerSpawning`, v6+). |
| `SPECTATORS` | `SPECTATORS` | Lists dead players and whom they spectate (`Player.SpectatedPlayer`, v11+). |
| `CUFFS` | `CUFFS` | Lists handcuffed players and their cuffers (`Player.Cuffer`). |
| `TIMING` | `TIMING <delay [sec]\|repeat [interval] [count]\|countdown [n]\|thread\|throw\|restart\|status\|cancel>` | Tests the `Timing` scheduler: delayed, periodic and coroutine tasks, cross-thread scheduling, exception isolation and round-restart cancellation. |
| `llping` / `llheal` / `.llme` / `llthrow` | `llping` (any source), `llheal <players>` (RA/console, permission `exampleplugin.heal`), `.llme` (player console), `llthrow` | `[Command]` attribute examples: sources, permissions, aliases (`llhp`), instance state, exception handling. |
