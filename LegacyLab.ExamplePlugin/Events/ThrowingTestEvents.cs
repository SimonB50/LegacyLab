using System;

using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.EventArgs.Server;

namespace LegacyLab.ExamplePlugin;

/// <summary>
/// Throws from command handlers while <c>EVENTBLOCK exception on</c> is active, to verify that one failing handler is logged
/// (with the plugin name) and does not stop <see cref="ExampleEvents"/> or the command itself.
/// </summary>
public class ThrowingTestEvents : EventModule
{
    public override void OnRemoteAdminCommandExecuting(RemoteAdminCommandExecutingEventArgs ev)
    {
        if (ExamplePlugin.ThrowInHandlers && ev.Command != "REQUEST_DATA")
            throw new InvalidOperationException($"Intentional test exception for RA command {ev.Command} (EVENTBLOCK exception).");
    }

    public override void OnConsoleCommandExecuting(ConsoleCommandExecutingEventArgs ev)
    {
        if (ExamplePlugin.ThrowInHandlers)
            throw new InvalidOperationException($"Intentional test exception for console command {ev.Command} (EVENTBLOCK exception).");
    }

    public override void OnPlayerConsoleCommandExecuting(PlayerConsoleCommandExecutingEventArgs ev)
    {
        if (ExamplePlugin.ThrowInHandlers)
            throw new InvalidOperationException($"Intentional test exception for player console command {ev.Command} (EVENTBLOCK exception).");
    }
}
