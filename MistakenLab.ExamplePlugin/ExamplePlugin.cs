using System;

using MistakenLab.API.Enums.Plugin;
using MistakenLab.API.Events;
using MistakenLab.API.Events.EventArgs.Player;
#if SERVER_IS_8
using MistakenLab.API.Events.Patches.RemoteAdmin;
#endif
using MistakenLab.API.Features;
using MistakenLab.API.Loader.Plugin;

namespace MistakenLab.ExamplePlugin;

/// <summary>
/// A minimal example plugin demonstrating how to use the plugin loader and event handlers.
/// </summary>
public class ExamplePlugin : Plugin<ExampleConfig>
{
    /// <inheritdoc />
    public override string Author => "SkibidiSigma67";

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

        // Subscribe to player ban events
        PlayerEvents.PlayerBanning += OnPlayerBanning;
        PlayerEvents.PlayerBanned += OnPlayerBanned;

#if SERVER_IS_8
        // Example: Register a custom hook for a Remote Admin command.
        // This allows intercepting commands (like GOD, MUTE, etc.) directly before execution.
        RemoteAdminHooks.Register("GOD", OnGodCommandExecuting);
#endif
    }

    /// <inheritdoc />
    public override void OnDisabled()
    {
        // Unsubscribe from events to prevent memory leaks and dangling handlers
        PlayerEvents.PlayerBanning -= OnPlayerBanning;
        PlayerEvents.PlayerBanned -= OnPlayerBanned;

        ConsoleLogger.Info($"[{Name}] Goodbye!");
    }

    /// <summary>
    /// Invoked before a player is banned (from Remote Admin, console, or code).
    /// Plugins can cancel the ban and provide a reason that displays in Remote Admin UI.
    /// </summary>
    /// <param name="ev">The event arguments containing ban information.</param>
    private void OnPlayerBanning(PlayerBanningEventArgs ev)
    {
        ConsoleLogger.Info($"[{Name}] Player {ev.Player?.Nickname} (ID: {ev.Player?.Id}) is being banned for {ev.Duration} minute(s).");
        // Example: Fully disable banning and display it in RemoteAdmin
        ev.IsAllowed = false; // Disable command execution
        ev.Response = "Not Skibidi!"; // Display this text in RA of the user
        ConsoleLogger.Warn($"[{Name}] Ban cancelled: {ev.Player?.Nickname} is not so skibidi!."); // Log info in the console
    }

    /// <summary>
    /// Invoked after a player has been successfully banned.
    /// </summary>
    /// <param name="ev">The event arguments containing details about the completed ban.</param>
    private void OnPlayerBanned(PlayerBannedEventArgs ev)
    {
        ConsoleLogger.Info($"[{Name}] Player {ev.Player?.Nickname} has been banned for {ev.Duration} minute(s).");
    }

#if SERVER_IS_8
    /// <summary>
    /// Example handler for intercepting the Remote Admin "GOD" command.
    /// Demonstrates how to use <see cref="RaContext"/> to filter targets or deny commands.
    /// </summary>
    /// <param name="ctx">The Remote Admin command context.</param>
    private void OnGodCommandExecuting(RaContext ctx)
    {
        ConsoleLogger.Info($"[{Name}] Remote Admin GOD command executed by {ctx.Sender?.Nickname} on {ctx.Targets.Count} player(s).");
    }
#endif
}
