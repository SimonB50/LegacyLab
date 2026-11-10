#if SERVER_GE_8
using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Player;

using RemoteAdmin;

namespace LegacyLab.API.Events.Patches.Player;

[HarmonyPatch(typeof(QueryProcessor), nameof(QueryProcessor.ProcessGameConsoleQuery))]
public static class ConsoleCommandExecutingPatch
{
    public static bool Prefix(QueryProcessor __instance, string query)
    {
        string[] parts = CommandLine.Split(query);
        if (parts.Length == 0 || __instance == null)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var ev = new PlayerConsoleCommandExecutingEventArgs(player, query, parts[0], CommandLine.Tail(parts));
        PlayerEvents.OnPlayerConsoleCommandExecuting(ev);

        if (ev.IsAllowed)
            return true;

        if (!string.IsNullOrEmpty(ev.Response))
            player.SendConsoleMessage(ev.Response, ev.IsSuccess ? "green" : "red");

        return false;
    }
}
#endif
