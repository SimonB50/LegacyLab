# LegacyLab

**LegacyLab** is a unified, multi-version plugin framework and API for **SCP: Secret Laboratory** dedicated servers. It targets **10 major game versions (`v5` through `v14`)** from a single codebase using MSBuild conditional properties, automatic assembly publicizing, and C# preprocessor symbols (`SERVER_IS_N`, `SERVER_GE_N`, `SERVER_LE_N`).

---

## Documentation

| Guide | Contents |
| :--- | :--- |
| [Getting Started](docs/GettingStarted.md) | Server setup, runtime directories, creating a plugin (template or manual), configs & YAML. |
| [API Overview](docs/ApiOverview.md) | Wrappers (`Player`, `Server`, `Round`, `Map`, ...), version-independent enums, networking helpers. |
| [Events Reference](docs/Events.md) | Every event, its supported versions, writable arguments and caveats. |
| [Commands](docs/Commands.md) | `[Command]` attribute commands and `Hooks.Register` for game commands. |
| [Scheduler (Timing)](docs/Timing.md) | Delayed, periodic and coroutine tasks on the main thread. |
| [Permissions](docs/Permissions.md) | `permissions.yml` groups and permission nodes for plugin commands. |
| [HUD (Hint Framework)](docs/Hud.md) | Per-player HUD combining hint elements from all plugins. |
| [Version Support](docs/VersionSupport.md) | Per-version notes, unsupported-feature behaviour, runtime version checks. |
| [In-Game Testing](docs/Testing.md) | ExamplePlugin test scenarios, commands and verification status. |

The same pages, plus the generated API reference, are published at **https://simonb50.github.io/LegacyLab/** (built with [docfx](https://dotnet.github.io/docfx/), see [Documentation Site](#documentation-site)).

---

## Project Structure

| Project | Description |
| :--- | :--- |
| **`LegacyLab.API`** | Core plugin loader, YAML configuration manager, Harmony event system, Remote Admin command hooks, version-independent enums, networking/desync helpers (`NetworkHelper`), and high-level wrappers (`Player`, `Server`, `Round`, `Map`, `Room`, `Door`, `Item`, `Pickup`, ...). |
| **`LegacyLab.Bootstrap`** | Lightweight bootstrapper injected into `ServerConsole.Start`. Initializes the `%AppData%/LegacyLab/global` directory structure, preloads `0Harmony.dll` and `LegacyLab.API.dll`, and starts the loader. |
| **`LegacyLab.Patcher`** | `dnlib`-based IL patcher executed automatically during the `LegacyLab.Bootstrap` post-build step to inject `Bootstrap.Load()` into `Assembly-CSharp.dll`. |
| **`LegacyLab.ExamplePlugin`** | Reference plugin showcasing configuration, `EventModule` and static event handlers, wrapper APIs, and Remote Admin test commands. |
| **`LegacyLab.Template`** | `dotnet new` plugin template (`llplugin`) supporting multi-version compilation against the `LegacyLab.API.v{N}` NuGet packages. |

---

## Supported Game Versions (`v5` – `v14`)

| Target Framework | Versions | Networking |
| :--- | :--- | :--- |
| `net35` | `v5`, `v7` | UNet |
| `net472` | `v6`, `v8` | UNet |
| `net472` | `v9`, `v10`, `v11` | Mirror |
| `net48` | `v12`, `v13`, `v14` | Mirror |

Each version compiles against the reference assemblies in `deps/v{N}/` and outputs to `bin/{Configuration}/v{N}/`. Per-version notes: [Version Support](docs/VersionSupport.md#game-versions).

---

## Building

### 1. All Supported Versions (`build.ps1`)

The build script builds `Patcher`, `API`, `ExamplePlugin` and `Bootstrap` (including IL patching of `Assembly-CSharp.dll`) for every version:

```powershell
# Build all versions (v5 through v14) in Debug mode
.\build.ps1

# Build specific versions
.\build.ps1 -Versions 5, 11, 13

# Build in Release mode without ExamplePlugin
.\build.ps1 -Configuration Release -SkipExample

# Build and pack the LegacyLab.API packages and LegacyLab.Template into the local NuGet source
.\build.ps1 -Pack
```

> **Note:** `build.ps1` clears the `obj/` directories between versions to prevent MSBuild cache collisions when switching between `net35`, `net472` and `net48`.

### 2. In Rider / Visual Studio

In [`LegacyLab.props`](./LegacyLab.props), set `<MajorVersion>` to the version you want active in the IDE:

```xml
<MajorVersion Condition="'$(MajorVersion)' == ''">13</MajorVersion>
```

Reload the project to switch target frameworks, reference assemblies and active `#if` blocks.

To compile against assemblies from somewhere else (e.g. a local server install), create `ReferencePath.props.user` next to `Directory.Build.targets` and set `<ReferencePath>` in it; the file is git-ignored.

### 3. Single Version from the CLI

Pass `-p:MajorVersion=<N>` to `dotnet build`:

```powershell
dotnet build LegacyLab.API/LegacyLab.API.csproj -p:MajorVersion=13
dotnet build LegacyLab.ExamplePlugin/LegacyLab.ExamplePlugin.csproj -p:MajorVersion=13
```

### 4. Writing Version-Specific Code

Every build defines three families of symbols for the selected `MajorVersion` (see [`LegacyLab.GameVersion.props`](./LegacyLab.API/build/LegacyLab.GameVersion.props)); plugins get the same symbols through the `LegacyLab.API.v{N}` package:

| Symbol | Meaning | Example |
| :--- | :--- | :--- |
| `SERVER_IS_N` | exactly version `N` | `#if SERVER_IS_6` |
| `SERVER_GE_N` | version `N` or newer | `#if SERVER_GE_9` (Mirror) |
| `SERVER_LE_N` | version `N` or older | `#if SERVER_LE_8` (UNet) |

Combine them for ranges, e.g. `#if SERVER_GE_10 && SERVER_LE_11`. Prefer range symbols over long `SERVER_IS_a || SERVER_IS_b || ...` chains. For runtime checks use `GameVersion` and `VersionSupport` ([Version Support](docs/VersionSupport.md)).

### 5. Running the Patcher Manually

The Bootstrap build patches `deps/v{N}/Assembly-CSharp.dll` automatically. To patch another assembly (e.g. a server install):

```powershell
dotnet LegacyLab.Patcher/bin/Debug/LegacyLab.Patcher.dll <Assembly-CSharp.dll> [LegacyLab.Bootstrap.dll] [output.dll]
```

Without arguments the patcher asks for the input path interactively.

---

## Installing on a Server

Copy the patched `bin/<Configuration>/v<N>/Assembly-CSharp.dll` into the server's `SCPSL_Data/Managed/` (back up the original first), then start the server once to create the LegacyLab directories. Directory layout and plugin installation: [Getting Started](docs/GettingStarted.md#server-setup).

---

## Writing a Plugin

```csharp
using System;
using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Features;
using LegacyLab.API.Loader.Plugin;

public class MyPlugin : Plugin
{
    public override string Author => "YourName";
    public override string Name => "MyPlugin";
    public override Version Version => new Version(1, 0, 0);

    public override void OnEnabled() => ConsoleLogger.Info($"{Name} enabled!");

    public override void OnDisabled() => ConsoleLogger.Info($"{Name} disabled!");
}

// Registered automatically when the plugin is enabled.
public class MyEvents : EventModule
{
    public override void OnPlayerJoined(PlayerJoinedEventArgs ev) => ev.Player.Broadcast("<color=lime>Welcome!</color>", 5);
}
```

The `dotnet new llplugin` template, configs and commands are covered in [Getting Started](docs/GettingStarted.md#creating-a-plugin).

---

## Documentation Site

The docfx site is built from `index.md`, `docs/` and the API reference of `LegacyLab.API` (generated from the `v14` build; the Harmony patch classes are left out by `filterConfig.yml`). To build it locally:

```powershell
dotnet tool install --global docfx
dotnet build LegacyLab.API/LegacyLab.API.csproj -p:MajorVersion=14
docfx docfx.json --serve
```

The [`Docs`](.github/workflows/docs.yml) GitHub Actions workflow builds the site and deploys it to GitHub Pages on every push to `master` that changes the docs or the API.

---

## License

LegacyLab is licensed under the [MIT License](LICENSE).
