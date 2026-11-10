using System;
using System.Collections.Generic;

using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Decontamination;
using LegacyLab.API.Events.EventArgs.Intercom;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.EventArgs.Round;
using LegacyLab.API.Events.EventArgs.Scp914;
using LegacyLab.API.Events.EventArgs.Server;
using LegacyLab.API.Events.EventArgs.Warhead;
using LegacyLab.API.Features;

namespace LegacyLab.ExamplePlugin;

public partial class ExampleEvents
{
    public override void OnWaitingForPlayers()
    {
        SpinbotStreakByPlayerId.Clear();
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) Waiting for players...");
    }

    // Command events: every RA / server console / player console command is logged.
    // EVENTBLOCK racmd on  -> blocks every RA command except EVENTBLOCK and REQUEST_DATA.
    // Server console: lltest [text] is answered by the plugin. Player console (v8+): .lltest [text] (green), .lltestfail (red).
    public override void OnRemoteAdminCommandExecuting(RemoteAdminCommandExecutingEventArgs ev)
    {
        string sender = ev.Sender != null ? $"{ev.Sender.Nickname} (ID: {ev.Sender.Id})" : "server console";
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) RA command from {sender}: {ev.Command} [{string.Join(", ", ev.Arguments)}]");

        if (!ExamplePlugin.BlockRaCommands || ev.Command == "EVENTBLOCK" || ev.Command == "REQUEST_DATA")
            return;

        ev.IsAllowed = false;
        ev.Response = $"{ev.Command} is blocked by ExamplePlugin (EVENTBLOCK racmd).";
        ConsoleLogger.Warn($"[ExamplePlugin] Blocked RA command {ev.Command} (EVENTBLOCK active).");
    }

    public override void OnConsoleCommandExecuting(ConsoleCommandExecutingEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Server console command: {ev.Command} [{string.Join(", ", ev.Arguments)}]");

        if (!string.Equals(ev.Command, "lltest", StringComparison.OrdinalIgnoreCase))
            return;

        ev.IsAllowed = false;
        ev.Response = $"ExamplePlugin handled 'lltest' (args: {ev.Arguments.Length}): {string.Join(" ", ev.Arguments)}";
    }

    public override void OnPlayerConsoleCommandExecuting(PlayerConsoleCommandExecutingEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Player console command from {ev.Player?.Nickname} (ID: {ev.Player?.Id}): {ev.Command} [{string.Join(", ", ev.Arguments)}]");

        if (string.Equals(ev.Command, "lltest", StringComparison.OrdinalIgnoreCase))
        {
            ev.IsAllowed = false;
            ev.IsSuccess = true;
            ev.Response = $"ExamplePlugin: hello {ev.Player?.Nickname}, role {ev.Player?.RoleType}. Args: {string.Join(" ", ev.Arguments)}";
        }
        else if (string.Equals(ev.Command, "lltestfail", StringComparison.OrdinalIgnoreCase))
        {
            ev.IsAllowed = false;
            ev.IsSuccess = false;
            ev.Response = "ExamplePlugin: this reply should be red.";
        }
    }
}
