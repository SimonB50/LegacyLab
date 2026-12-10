---
_layout: landing
---

# Welcome to LegacyLab Documentation

**LegacyLab** is a unified, multi-version plugin framework and API for **SCP: Secret Laboratory** dedicated servers. It enables developers to target **10 major game versions (`v5` through `v14`)** from a single codebase using MSBuild conditional properties, automatic assembly publicizing, and version-aware preprocessor symbols.

---

## Documentation Sections

Explore the documentation guides and API references:

| Section | Description |
| :--- | :--- |
| **[Events Reference](docs/Events.md)** | Complete guide to all server, round, player, facility, and network events, including version availability, writable arguments, and handler conventions. |
| **[Scheduler (Timing)](docs/Timing.md)** | Delayed, periodic and coroutine tasks on the main thread, with automatic cancellation on round restart and plugin disable. Identical on every game version. |
| **[Commands](docs/Commands.md)** | `[Command]` attribute commands for Remote Admin, server console and player console with permissions and aliases, and `Hooks.Register` for intercepting game commands. |
| **[In-Game Testing](docs/Testing.md)** | Instructions for testing plugins and patches in real servers, covering the `ExamplePlugin` test suite, verification matrices, and the `EVENTBLOCK` test command. |
| **[API Reference](xref:LegacyLab.API.Events)** | Full .NET API reference documentation for the `LegacyLab.API` assembly, including wrappers, enums, events, and loader systems. |

---

## Key Highlights

- **Multi-Version Targeting (`v5` – `v14`):** Supports legacy Mono .NET 3.5 UNet servers all the way up to modern .NET 4.8 Mirror servers seamlessly.
- **Unified Wrappers:** Clean, high-level object wrappers for `Player`, `Server`, `Round`, `Map`, `Room`, `Door`, `Elevator`, `TeslaGate`, `Item`, `Pickup`, and more.
- **Modular Event System:** Subscribe via auto-registered `EventModule` subclasses or static event delegates (`ServerEvents`, `PlayerEvents`, `RoundEvents`, etc.).
- **Built-in Safe Execution:** Event handler exceptions are caught and logged per-plugin, preventing crashes from cascading to other plugins or the server engine.
- **Universal YAML Engine:** A custom, reflection-based YAML serializer that works identically across all .NET runtime profiles without external dependency conflicts.

---

## Quick Example

Creating a plugin with LegacyLab is simple and declarative:

```csharp
using System;
using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Features;
using LegacyLab.API.Loader.Plugin;

namespace MyPlugin;

public class MyConfig
{
    public bool IsEnabled { get; set; } = true;
    public string WelcomeMessage { get; set; } = "<color=cyan>Welcome to the server!</color>";
}

public class MyPlugin : Plugin<MyConfig>
{
    public override string Name => "MyPlugin";
    public override string Author => "Developer";
    public override Version Version => new Version(1, 0, 0);

    public override void OnEnabled()
    {
        ConsoleLogger.Info($"{Name} v{Version} initialized!");
    }
}

// Automatically instantiated and registered when AutoRegisterModules is true
public class MyEvents : EventModule
{
    public override void OnPlayerJoined(PlayerJoinedEventArgs ev)
    {
        ev.Player.Broadcast("<color=lime>Welcome!</color>", 5);
    }
}
```
