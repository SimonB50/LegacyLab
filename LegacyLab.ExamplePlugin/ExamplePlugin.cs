using System;
using System.Collections.Generic;
using System.Text;

using LegacyLab.API.Enums;
using LegacyLab.API.Enums.Plugin;
using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.Patches.RemoteAdmin;
using LegacyLab.API.Features;
using LegacyLab.API.Features.Wrappers;
using LegacyLab.API.Loader.Plugin;

using Decontamination = LegacyLab.API.Features.Wrappers.Decontamination;
using Door = LegacyLab.API.Features.Wrappers.Door;
using Elevator = LegacyLab.API.Features.Wrappers.Elevator;
using Intercom = LegacyLab.API.Features.Wrappers.Intercom;
using Map = LegacyLab.API.Features.Wrappers.Map;
using Respawn = LegacyLab.API.Features.Wrappers.Respawn;
using Room = LegacyLab.API.Features.Wrappers.Room;
using Round = LegacyLab.API.Features.Wrappers.Round;
using TeslaGate = LegacyLab.API.Features.Wrappers.TeslaGate;
using Warhead = LegacyLab.API.Features.Wrappers.Warhead;

namespace LegacyLab.ExamplePlugin;

/// <summary>
/// A minimal example plugin demonstrating how to use the plugin loader and event handlers.
/// </summary>
public partial class ExamplePlugin : Plugin<ExampleConfig>
{
    /// <inheritdoc />
    public override string Author => "Mistaken Development";

    /// <inheritdoc />
    public override string Name => "ExamplePlugin";

    /// <inheritdoc />
    public override string Description => "A simple example plugin for reference.";

    /// <inheritdoc />
    public override Version Version => new(1, 0, 0);

    /// <inheritdoc />
    public override LoadPriority Priority { get; set; } = LoadPriority.Medium;

    /// <inheritdoc />
    public override bool IsEnabled => Config.IsEnabled;

    /// <inheritdoc />
    public override void OnEnabled()
    {
        ConsoleLogger.Info($"[{Name}] {Config.GreetingMessage}");

        // Note: Event handlers are automatically registered via ExampleEvents : EventModule!
        // No manual PlayerEvents.X += ... or -= ... needed!
        // The test commands in Commands/ use [Command] and are registered automatically too.

        // Example: Register a custom hook for a built-in Remote Admin command (GOD).
        // This allows intercepting commands (like GOD, MUTE, etc.) directly before execution,
        // and optionally overriding their description, usage, or aliases in the Remote Admin UI (v11+).
        Hooks.Register(
            "GOD",
            OnGodCommandExecuting,
            description: "Enables or disables Sigma Godmode (Hooked by ExamplePlugin).");
    }

    /// <inheritdoc />
    public override void OnDisabled()
    {
        ConsoleLogger.Info($"[{Name}] Goodbye!");
    }

    public static bool BlockShooting { get; set; }

    public static bool BlockReloading { get; set; }

    public static bool BlockUsing { get; set; }

    public static bool BlockThrowing { get; set; }

    public static bool BlockMuting { get; set; }

    public static bool BlockHurting { get; set; }

    public static bool BlockDying { get; set; }

    public static bool BlockRoleChange { get; set; }

    public static bool BlockEscaping { get; set; }

    public static bool BlockElevator { get; set; }

    public static bool BlockTesla { get; set; }

    public static bool BlockRespawn { get; set; }

    public static bool BlockPickingUp { get; set; }

    public static bool BlockDropping { get; set; }

    public static bool BlockScp914 { get; set; }

    public static bool BlockBanning { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether every Remote Admin command except EVENTBLOCK is blocked (see <see cref="CommandTestEvents"/>).
    /// </summary>
    public static bool BlockRaCommands { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="ThrowingTestEvents"/> throws from command handlers.
    /// </summary>
    public static bool ThrowInHandlers { get; set; }

    public static bool BlockCuffing { get; set; }

    public static bool BlockUncuffing { get; set; }

    public static bool BlockRagdolls { get; set; }

    public static bool BlockGrenades { get; set; }

    public static bool BlockFlash { get; set; }

    public static bool BlockLockers { get; set; }

    public static bool BlockGenerators { get; set; }

    public static bool BlockReviving { get; set; }

    public static bool BlockEnraging { get; set; }

    public static bool BlockContaining { get; set; }

    public static bool BlockPocketEntering { get; set; }

    public static bool BlockPocketEscaping { get; set; }

    public static bool BlockPocketDeath { get; set; }

    public static bool Block079Experience { get; set; }

    public static bool Boost079Experience { get; set; }

    public static bool Block079Level { get; set; }

    public static bool Block079Door { get; set; }

    public static bool Block079DoorLock { get; set; }

    public static bool Block079Tesla { get; set; }

    public static bool Block079Elevator { get; set; }

    public static bool Block079Lockdown { get; set; }

    public static bool Block079Speaker { get; set; }

    public static bool Block106Portal { get; set; }

    public static bool Block106Teleport { get; set; }

    public static bool Block106Stalk { get; set; }

    public static bool Block096Target { get; set; }

    public static bool Block096Charge { get; set; }

    public static bool Block096Pry { get; set; }

    public static bool Block173Tantrum { get; set; }

    public static bool Block173Breakneck { get; set; }

    public static bool Block173Blink { get; set; }

    public static bool Block939Cloud { get; set; }

    public static bool Block939Lunge { get; set; }

    public static bool Block049Sense { get; set; }

    public static bool Block049Call { get; set; }
}
