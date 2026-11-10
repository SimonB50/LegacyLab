using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Server;
using LegacyLab.API.Features.Commands;

namespace LegacyLab.API.Events.Patches.Server;

[HarmonyPatch(typeof(ServerConsole), nameof(ServerConsole.EnterCommand))]
public static class ConsoleCommandExecutingPatch
{
    public static bool Prefix(string cmds, ref string __result)
    {
        string[] parts = CommandLine.Split(cmds);
        if (parts.Length == 0)
            return true;

        var ev = new ConsoleCommandExecutingEventArgs(cmds, parts[0], CommandLine.Tail(parts));
        ServerEvents.OnConsoleCommandExecuting(ev);

        if (!ev.IsAllowed)
        {
            __result = ev.Response ?? string.Empty;
            return false;
        }

        // [Command] commands run after the event, so plugins blocking the command also block them.
        if (CommandManager.TryExecute(CommandType.ServerConsole, null, parts[0], ev.Arguments, cmds, out string response, out _))
        {
            __result = response;
            return false;
        }

        return true;
    }
}
