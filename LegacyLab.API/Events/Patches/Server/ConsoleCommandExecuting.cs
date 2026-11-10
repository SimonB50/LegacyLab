using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Server;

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

        if (ev.IsAllowed)
            return true;

        __result = ev.Response ?? string.Empty;
        return false;
    }
}
