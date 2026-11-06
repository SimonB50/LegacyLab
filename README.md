# MistakenLab

**MistakenLab** is a unified, multi-version plugin framework and API for **SCP: Secret Laboratory** dedicated servers. It targets **9 major game versions (`v5` through `v13`)** from a single codebase using MSBuild conditional properties, automatic assembly publicizing, and C# preprocessor directives (`SERVER_IS_X`).

---

## Project Structure

| Project | Description |
| :--- | :--- |
| **`MistakenLab.API`** | Core plugin loader, YAML configuration manager, Harmony event system, Remote Admin command hooks, version-agnostic smart enums, and high-level wrappers (`Player`, `Server`, `Round`, `Warhead`, `Decontamination`, `Intercom`, `Door`, `Item`, `Pickup`). |
| **`MistakenLab.Bootstrap`** | Lightweight bootstrapper injected into `ServerConsole.Start`. Initializes the `%AppData%/MistakenLab/global` directory structure, preloads `0Harmony.dll`, `YamlDotNet.dll`, and `MistakenLab.API.dll`, and starts the loader. |
| **`MistakenLab.Patcher`** | `dnlib`-based IL patcher executed automatically during the `MistakenLab.Bootstrap` post-build step to inject `Bootstrap.Load()` into `Assembly-CSharp.dll`. |
| **`MistakenLab.ExamplePlugin`** | Reference plugin showcasing configuration, `EventModule` & static event handlers, wrapper APIs, and custom Remote Admin test commands. |

---

## Supported Game Versions (`v5` – `v13`)

MistakenLab compiles against version-specific reference assemblies in `deps\v{MajorVersion}\` and outputs isolated build artifacts to `bin\{Configuration}\v{MajorVersion}\`.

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

---

## How to Build

### 1. Build All Supported Versions (`build.ps1`)
Use the included PowerShell build script to build `Patcher`, `API`, `ExamplePlugin`, and `Bootstrap` (including IL patching of `Assembly-CSharp.dll`) across all versions:

```powershell
# Build all versions (v5 through v13) in Debug mode
.\build.ps1

# Build specific versions
.\build.ps1 -Versions 5, 11, 13

# Build in Release mode without ExamplePlugin
.\build.ps1 -Configuration Release -SkipExample
```

> **Note:** `build.ps1` automatically clears `obj/` directories between versions to prevent MSBuild cache collisions when switching between `net35`, `net472`, and `net48`.

### 2. In Rider / Visual Studio (IDE)
In [`MistakenLab.props`](./MistakenLab.props), set `<MajorVersion>` to the version you want active in the IDE:

```xml
<MajorVersion Condition="$(MajorVersion) == ''">13</MajorVersion>
```

Reload the project in your IDE to switch target frameworks, reference assemblies, and active `#if SERVER_IS_X` preprocessor blocks.

### 3. Single-Version CLI Build
Pass `-p:MajorVersion=<Version>` to `dotnet build`:

```powershell
dotnet build MistakenLab.API/MistakenLab.API.csproj -p:MajorVersion=13
dotnet build MistakenLab.ExamplePlugin/MistakenLab.ExamplePlugin.csproj -p:MajorVersion=13
```

---

## Server Installation & Runtime Directories

### 1. Install the Patched Server Assembly
After building for your target version `v{X}`, copy the patched `Assembly-CSharp.dll` from:
```text
bin/<Configuration>/v<MajorVersion>/Assembly-CSharp.dll
```
into your server's `SCPSL_Data/Managed/Assembly-CSharp.dll` (backing up the original file first).

### 2. Runtime Directory Layout
On startup, `MistakenLab.Bootstrap` initializes the following directory structure under `%AppData%\MistakenLab` (Windows) or `~/.config/MistakenLab` (Linux):

```text
MistakenLab/
└── global/
    ├── dependencies/          # Required core & third-party libraries
    │   ├── MistakenLab.API.dll
    │   ├── 0Harmony.dll
    │   └── YamlDotNet.dll
    ├── plugins/               # Place plugin .dll files here
    │   └── MistakenLab.ExamplePlugin.dll
    └── configs/               # Auto-generated plugin YAML configurations
        └── ExamplePlugin.yml
```

---

## Creating a Plugin (Quickstart)

Plugins reference `MistakenLab.API.dll` and inherit from `Plugin<TConfig>` (or `Plugin` if no configuration file is needed).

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

### 2. Create the Main Plugin Class
```csharp
using System;
using MistakenLab.API.Features;
using MistakenLab.API.Features.Wrappers;
using MistakenLab.API.Loader.Plugin;

namespace MyPlugin;

public class MyPlugin : Plugin<MyConfig>
{
    public override string Author => "YourName";
    public override string Name => "MyPlugin";
    public override string Description => "Example MistakenLab plugin";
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

            target.SendBroadcast("Hello from Remote Admin!", 5);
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
using MistakenLab.API.Events;
using MistakenLab.API.Events.EventArgs.Player;
using MistakenLab.API.Events.EventArgs.Round;

namespace MyPlugin;

public class MyEvents : EventModule
{
    public override void OnPlayerJoined(PlayerJoinedEventArgs ev)
    {
        ev.Player.SendBroadcast("<color=lime>Welcome!</color>", 5);
    }

    public override void OnRoundStarted(RoundStartedEventArgs ev)
    {
        Server.SendBroadcast("The round has started!", 5);
    }

    public override void OnInteractingDoor(InteractingDoorEventArgs ev)
    {
        // Cancel door interaction or override permissions
        // ev.IsAllowed = false;
    }
}
```

#### Option B: Static Event Subscriptions
Subscribe directly to `ServerEvents`, `RoundEvents`, `PlayerEvents`, `WarheadEvents`, `DecontaminationEvents`, or `IntercomEvents`:

```csharp
PlayerEvents.PlayerJoined += OnPlayerJoined;
WarheadEvents.Starting += OnWarheadStarting;
DecontaminationEvents.Decontaminating += OnDecontaminating;
```

---

## API Features & Wrappers Overview

### Wrappers (`MistakenLab.API.Features.Wrappers`)

- **`Player`**:
  - **Identity & Info**: `Id`, `UserId`, `Nickname`, `DisplayNickname`, `CustomInfo` (`v9+`), `IpAddress`, `GameObject`, `Connection`, `IsHost`.
  - **Roles & State**: `RoleType`, `Team`, `IsAlive`, `IsDead`, `IsScp`, `IsHuman`, `IsTutorial`, `SetRole(RoleType)`.
  - **Health & Combat**: `Health`, `HP`, `MaxHP`, `Heal()`, `Heal(float)`, `SetHP(int)`, `Hurt(float, DamageType, string)`, `Kill(DamageType)`.
  - **Transform & Teleportation**: `Position` (`PositionX`/`Y`/`Z`), `Rotation`, `Scale` (`ScaleX`/`Y`/`Z`, synced to clients on `v9+` Mirror), `Teleport(Vector3)`, `Teleport(float, float, float)`, `Teleport(Player)`, `Teleport(Door)`, `SetRotation(...)`, `SetScale(...)`.
  - **Flags & Moderation**: `IsGodModeEnabled`, `IsBypassModeEnabled`, `IsNoclipEnabled`, `IsMuted`, `IsIntercomMuted`, `Kick(string)`, `Ban(int, string)`, `BadgeText`, `BadgeColor`.
  - **Inventory**: `Items`, `CurrentItem`, `IsInventoryFull`, `HasItem(ItemType)`, `CountItem(ItemType)`, `AddItem(ItemType)`, `RemoveItem(Item)`, `ClearInventory()`.
  - **Communication**: `SendBroadcast(string, ushort, bool)`, `ClearBroadcasts()`, `SendConsoleMessage(string, string)`.
- **`Server`**:
  - `Name`, `Port`, `IpAddress`, `PlayerCount`, `MaxPlayers`, `Tps`.
  - `SendBroadcast(string, ushort, bool)`, `ClearBroadcasts()`, `BanPlayer(Player, string, long)`, `BanIp(string, long)`, `RegisterRaCommand(string, Action<RaContext>)`, `UnregisterRaCommand(string)`.
- **`Round`**:
  - `IsStarted`, `IsEnded`, `IsLocked`, `IsLobbyLocked`, `ElapsedTime`.
  - `Start()`, `ForceStart()`, `Restart()`, `EndRound()`.
- **`Warhead`**:
  - `IsArmed` (lever status), `IsInProgress`, `IsDetonated`, `IsLocked`, `IsKeycardActivated` (button unlocked), `DetonationTimer`.
  - `Start()`, `Stop()`, `Detonate()`, `Shake()`.
- **`Decontamination`**:
  - `IsDecontaminating`, `IsDecontaminated`, `IsDisabled`, `Time`, `ElapsedSeconds`, `RemainingSeconds`, `CurrentPhase`.
  - `Disable()`, `Enable()`, `ForceDecontaminate()`.
- **`Intercom`**:
  - `Speaker`, `IsSpeaking`, `RemainingCooldown`, `RemainingSpeechTime`, `MutedPlayers`.
  - `ResetCooldown()`, `ForceStop()`, `SetMute(Player, bool)`, `IsMuted(Player)`.
- **`Door`**:
  - `Door.List`, `Door.Get(...)`, `Name`, `DoorType`, `IsOpen`, `IsLocked`, `IsDestroyed`, `RequiredPermissions`, `Position`, `Rotation`.
  - `Open()`, `Close()`, `Lock()`, `Unlock()`, `Destroy()`.
- **`Item` & `Pickup`**:
  - `Pickup.List`, `Pickup.Spawn(ItemType, Vector3, Quaternion, ...)`, `Destroy()`, `Type`, `Serial`, `Durability`, `Ammo`, `MaxAmmo`, `AttachmentsCode`, `SightAttachment`, `BarrelAttachment`, `OtherAttachment`, `Position`, `Rotation`, `Scale`, `IsLocked`, `InUse`.

### Version-Agnostic Smart Enums (`MistakenLab.API.Enums`)
Because underlying game enums change numeric values or do not exist across all versions (`v5`–`v13`), MistakenLab provides version-independent smart enum classes with value equality (`==`, `!=`, `.Equals`) and parsing helpers:
- **`RoleType`** (`RoleType.ClassD`, `RoleType.Scp173`, `RoleType.NtfCaptain`, `RoleType.None`, `RoleType.TryParse(...)`, etc.)
- **`ItemType`** (`ItemType.KeycardO5`, `ItemType.GunE11SR`, `ItemType.Medkit`, `ItemType.SCP500`, etc.)
- **`DamageType`** (`DamageType.Tesla`, `DamageType.Nuke`, `DamageType.Falldown`, `DamageType.Scp173`, `DamageType.E11StandardRifle`, etc.)
- **`LeadingTeam`** (`LeadingTeam.FacilityForces`, `LeadingTeam.ChaosInsurgency`, `LeadingTeam.Anomalies`, `LeadingTeam.Draw`)

---

## Available Events

| Category | Events |
| :--- | :--- |
| **`ServerEvents`** | `WaitingForPlayers` |
| **`RoundEvents`** | `WaitingForPlayers`, `Starting` *(cancellable)*, `Started`, `Ending` *(cancellable, modifiable `LeadingTeam`)*, `Ended`, `Restarting` |
| **`PlayerEvents`** | `PlayerJoined`, `PlayerLeft`, `PlayerHurting` *(cancellable, modifiable `Amount`)*, `PlayerHurt`, `PlayerDying` *(cancellable)*, `PlayerDied`, `PlayerChangingRole` *(cancellable, modifiable `NewRole`)*, `PlayerChangedRole`, `PlayerEscaping` *(cancellable, modifiable `NewRole`)*, `PlayerEscaped`, `PlayerBanning` *(cancellable)*, `PlayerBanned`, `PlayerMuting` *(cancellable)*, `PlayerMuted`, `PlayerUnmuting` *(cancellable)*, `PlayerUnmuted`, `PlayerDroppingItem` *(cancellable)*, `PlayerPickingUpItem` *(cancellable)*, `PlayerChangingItem` *(cancellable)*, `PlayerShooting` *(cancellable)*, `PlayerReloadingWeapon` *(cancellable)*, `PlayerUsingItem` *(cancellable)*, `PlayerUsedItem`, `PlayerCancelledUsingItem` *(cancellable)*, `PlayerThrowingItem` *(cancellable)*, `PlayerThrownItem`, `PlayerCancelledThrowingItem` *(cancellable)*, `InteractingDoor` *(cancellable)*, `InteractedDoor` |
| **`WarheadEvents`** | `Starting` *(cancellable)*, `Started`, `Stopping` *(cancellable)*, `Stopped`, `Detonating` *(cancellable)*, `Detonated`, `ChangingLever` *(cancellable)*, `ChangingButton` *(cancellable)* |
| **`DecontaminationEvents`** | `Announcing` *(cancellable)*, `Decontaminating` *(cancellable)*, `Decontaminated` |
| **`IntercomEvents`** | `Speaking` *(cancellable)*, `SpeechEnded` |

---

## ExamplePlugin Built-In Remote Admin Commands

When `MistakenLab.ExamplePlugin.dll` is loaded, the following Remote Admin commands are available for testing:

| Command | Usage | Description |
| :--- | :--- | :--- |
| `TESTPLAYER` | `TESTPLAYER <id> <info\|hp\|heal\|god\|bypass\|noclip\|role\|tp\|tpto\|tpdoor\|scale\|nick\|cinfo\|badge>` | Tests `Player` properties, flags, teleportation, scaling, and roles. |
| `TESTROUND` | `TESTROUND <info\|start\|forcestart\|restart\|end\|lock\|lobbylock>` | Tests `Round` state and controls. |
| `TESTWARHEAD` | `TESTWARHEAD <info\|start\|stop\|detonate\|shake\|arm\|lock\|button\|timer>` | Tests `Warhead` countdown, lever, button, and locks. |
| `TESTDECONT` | `TESTDECONT <info\|force\|disable\|enable\|time>` | Tests `Decontamination` timer, phases, and instant disable/force. |
| `TESTINTERCOM` | `TESTINTERCOM <info\|reset\|stop\|mute\|unmute>` | Tests `Intercom` speaker state, cooldowns, and mutes. |
| `TESTDOOR` | `TESTDOOR <list\|info\|open\|close\|lock\|unlock\|destroy> [filter]` | Tests `Door` wrapper queries and actions. |
| `INV` | `INV <id> <list\|give\|remove\|clear\|current\|has\|count>` | Tests `Player` inventory management and `Item` wrappers. |
| `PICKUP` | `PICKUP [id] <list\|count\|spawn\|clear\|destroy\|pos\|scale\|ammo\|durability\|mods\|lock>` | Tests `Pickup` spawning, manipulation, attachments, and scaling. |
| `TESTMUTE` | `TESTMUTE <id> <status\|mute\|unmute\|imute\|iunmute\|block>` | Tests normal and intercom mutes plus mute event cancellation. |
| `EVENTBLOCK` | `EVENTBLOCK <status\|shoot\|reload\|use\|throw\|mute\|hurt\|die\|role\|escape\|all\|clear> [on\|off]` | Toggles cancellation of player, combat, role, and item events for testing. |
| `TEST` | `TEST <id> <hurt\|kill\|heal\|sethp\|maxhp\|role\|bc\|clearbc\|kick\|ban\|server>` | General combat, broadcast, and moderation test command. |
