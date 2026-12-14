# Getting Started

This page covers setting up a server with LegacyLab and writing a first plugin. Building LegacyLab itself from source (`build.ps1`, IDE setup, the patcher) is described in the repository's `README.md`.

---

## Server Setup

### 1. Install the Patched Server Assembly

The easiest way is a release: download `LegacyLab-<version>-SCPSL-v<N>.zip` for your game version from [GitHub Releases](https://github.com/SimonB50/LegacyLab/releases). It contains:

```text
SCPSL_Data/Managed/Assembly-CSharp.dll        # patched game assembly
LegacyLab/global/dependencies/LegacyLab.API.dll
LegacyLab/global/dependencies/0Harmony.dll
LegacyLab.Bootstrap.dll                       # only needed to patch another game build with the Patcher
```

Copy `SCPSL_Data/Managed/Assembly-CSharp.dll` over the server's own (back up the original first) and the `LegacyLab` folder into `%AppData%` (Windows) or `~/.config` (Linux). The zip's assembly is built from one game release (see [Game Builds](GameBuilds.md) for that release and how to download it); for another minor release, patch the server's `Assembly-CSharp.dll` with `LegacyLab.Patcher-Win.exe` / `LegacyLab.Patcher-Linux` from the same release:

```text
LegacyLab.Patcher-Linux <server>/SCPSL_Data/Managed/Assembly-CSharp.dll LegacyLab.Bootstrap.dll Assembly-CSharp.dll
```

When building from source instead, building `LegacyLab.Bootstrap` for a game version patches that version's `Assembly-CSharp.dll` so it loads LegacyLab on startup. Copy the patched file from:

```text
bin/<Configuration>/v<MajorVersion>/Assembly-CSharp.dll
```

into the server's `SCPSL_Data/Managed/Assembly-CSharp.dll` (back up the original first).

### 2. Runtime Directories

On startup, `LegacyLab.Bootstrap` creates the following structure under `%AppData%\LegacyLab` (Windows) or `~/.config/LegacyLab` (Linux):

```text
LegacyLab/
└── global/
    ├── permissions.yml        # LegacyLab permission groups (see Permissions)
    ├── dependencies/          # Core and third-party libraries
    │   ├── LegacyLab.API.dll
    │   └── 0Harmony.dll
    ├── plugins/               # Plugin .dll files
    │   └── LegacyLab.ExamplePlugin.dll
    └── configs/               # Generated plugin YAML configs
        └── ExamplePlugin.yml
```

`LegacyLab.API.dll` and `0Harmony.dll` must be in `dependencies/`; the Bootstrap logs which core files are missing.

---

## Creating a Plugin

### Using the `dotnet new` Template (Recommended)

1. **Build and pack the local packages.** From the LegacyLab repository, run:

   ```powershell
   .\build.ps1 -Pack
   ```

   This creates the `LegacyLab.API.v*` and `LegacyLab.Template` packages and registers them as the `LegacyLab-Local` NuGet source.

2. **Install the template:**

   ```powershell
   dotnet new install LegacyLab.Template
   # Or straight from the repository, without packing:
   # dotnet new install ./LegacyLab.Template
   ```

3. **Create a plugin project:**

   ```powershell
   dotnet new llplugin -n MyPlugin --Author "YourName" --GameVersion 13
   ```

4. **Build it:**

   ```powershell
   dotnet build MyPlugin
   ```

   The project builds once for every version in `<SupportedGameVersions>` (default: `11;12;13;14`) and writes each build to `bin/<Configuration>/v<MajorVersion>/`.

### Manual Setup

Plugins reference `LegacyLab.API.dll` (or the `LegacyLab.API.v{N}` NuGet package) and inherit from `Plugin<TConfig>`, or from `Plugin` if they need no config file.

#### 1. Configuration Class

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

#### 2. Plugin Class

```csharp
using System;
using LegacyLab.API.Features;
using LegacyLab.API.Loader.Plugin;

namespace MyPlugin;

public class MyPlugin : Plugin<MyConfig>
{
    public static MyPlugin Instance { get; private set; }

    public override string Author => "YourName";
    public override string Name => "MyPlugin";
    public override string Description => "Example LegacyLab plugin";
    public override Version Version => new Version(1, 0, 0);
    public override bool IsEnabled => Config.IsEnabled;

    public override void OnEnabled()
    {
        Instance = this;
        ConsoleLogger.Info($"{Name} v{Version} enabled!");
    }

    public override void OnDisabled()
    {
        ConsoleLogger.Info($"{Name} disabled!");
    }
}
```

`EventModule` subclasses and `[Command]` methods in the plugin's assembly are registered automatically when the plugin is enabled (`AutoRegisterModules` and `AutoRegisterCommands`, both `true` by default) and removed after `OnDisabled()`.

#### 3. Events

Handle events by overriding methods of an `EventModule`:

```csharp
using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.EventArgs.Round;
using LegacyLab.API.Features.Wrappers;

namespace MyPlugin;

public class MyEvents : EventModule
{
    public override void OnPlayerJoined(PlayerJoinedEventArgs ev)
    {
        ev.Player.Broadcast(MyPlugin.Instance.Config.WelcomeMessage, 5);
    }

    public override void OnRoundStarted(RoundStartedEventArgs ev)
    {
        Server.Broadcast("The round has started!", 5);
    }

    public override void OnInteractingDoor(InteractingDoorEventArgs ev)
    {
        // ev.IsAllowed = false; // cancels the interaction
    }
}
```

Or subscribe to the static events directly (`ServerEvents`, `RoundEvents`, `PlayerEvents`, `WarheadEvents`, `DecontaminationEvents`, `IntercomEvents`, `Scp914Events`, `MapEvents`, `ScpEvents`):

```csharp
PlayerEvents.PlayerJoined += OnPlayerJoined;
WarheadEvents.Starting += OnWarheadStarting;
```

Every event, its supported versions and caveats: [Events Reference](Events.md).

#### 4. Commands

```csharp
using LegacyLab.API.Features.Commands;
using LegacyLab.API.Features.Wrappers;

public static class MyCommands
{
    [Command("heal", CommandType.RemoteAdmin | CommandType.ServerConsole, Permission = "myplugin.heal", Usage = "<players>")]
    public static void Heal(CommandContext ctx)
    {
        foreach (Player player in ctx.GetPlayers(0))
            player.Heal();

        ctx.Reply("Done!");
    }
}
```

Sources, permissions, aliases and intercepting the game's own commands: [Commands](Commands.md).

---

## Configs & YAML

Configs are stored in `global/configs/<ConfigName>` (default `<Name>.yml`) and read with LegacyLab's own `Yaml` serializer (`LegacyLab.API.Loader.Yaml`). It behaves the same on every game version (YamlDotNet does not work on 5.1.1) and reads files written by YamlDotNet unchanged.

- Public properties (and fields) are written in snake_case and declaration order; `[Description]` becomes a `#` comment above the option. Reading also accepts PascalCase keys.
- Multi-line strings are written as literal blocks, which makes texts such as hints easy to edit:

  ```yaml
  # Hint shown when a player joins.
  welcome_hint: |
    <size=30><color=yellow>Welcome!</color></size>
    Read the rules: <b>.rules</b>
  ```

  Folded blocks (`>`), `|-` / `|+`, quoted strings with `\n` escapes, `[a, b]` / `{a: 1}` and lists of objects are supported too.
- Supported values: strings, numbers (invariant culture), booleans, enums, nullables, `DateTime` / `TimeSpan` / `Guid`, arrays, lists, sets, dictionaries, nested classes and structs (e.g. `Vector3`). Missing options keep their defaults, unknown keys are ignored, and invalid values keep their defaults with a warning in the console.
- After loading, the file is rewritten (adding new options and comments) only if its content changed; a file that cannot be parsed is left untouched and the defaults are used.
- Plugins can use the same serializer for their own files: `Yaml.Serialize(obj)`, `Yaml.Deserialize<T>(text)`, `Yaml.Populate(text, obj)`.

---

## Next Steps

- [API Overview](ApiOverview.md): the wrappers (`Player`, `Server`, `Round`, `Map`, ...) and version-independent enums.
- [Version Support](VersionSupport.md): what each game version supports and how to check it at runtime.
- [Scheduler (Timing)](Timing.md), [Permissions](Permissions.md), [HUD](Hud.md).
