using System;
using System.Collections.Generic;

using LegacyLab.API.Features.Commands;

using Player = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.ExamplePlugin;

/// <summary>
/// Examples (and tests) of <see cref="CommandAttribute"/> commands. They are registered automatically when the plugin
/// is enabled and removed when it is disabled.
/// </summary>
public class AttributeCommands
{
    private int _meUses;

    /// <summary>
    /// <c>llping</c> from any source: shows where it was typed and by whom.
    /// </summary>
    [Command("llping", CommandType.All, Description = "Replies with the command source (attribute command example).")]
    public static void Ping(CommandContext ctx)
    {
        string sender = ctx.IsServerConsole ? "the server console" : $"{ctx.Sender.Nickname} (ID: {ctx.Sender.Id})";
        ctx.Reply($"Pong! Source: {ctx.Source}, sender: {sender}, typed as '{ctx.UsedName}', {ctx.Arguments.Length} argument(s).");
    }

    /// <summary>
    /// <c>llheal &lt;players&gt;</c> (alias <c>llhp</c>): needs the <c>exampleplugin.heal</c> permission.
    /// </summary>
    [Command(
        "llheal",
        CommandType.RemoteAdmin | CommandType.ServerConsole,
        Aliases = new[] { "llhp" },
        Permission = "exampleplugin.heal",
        Description = "Heals players (attribute command example with a permission).",
        Usage = "<players: ids like 2.5, * or a nickname>")]
    public static void Heal(CommandContext ctx)
    {
        if (ctx.Arguments.Length == 0)
        {
            ctx.ReplyUsage();
            return;
        }

        List<Player> players = ctx.GetPlayers(0);
        if (players.Count == 0)
        {
            ctx.Reply($"No player matches '{ctx.GetArgument(0)}'.", false);
            return;
        }

        foreach (Player player in players)
            player.Heal();

        ctx.Reply($"Healed {players.Count} player(s).");
    }

    /// <summary>
    /// <c>.llme</c> in a player console (v8+): an instance command keeping state between uses.
    /// </summary>
    [Command("llme", CommandType.PlayerConsole, Description = "Shows information about you (instance command example).")]
    public void Me(CommandContext ctx)
    {
        _meUses++;
        ctx.Reply($"You are {ctx.Sender.Nickname}, role {ctx.Sender.RoleType}, HP {ctx.Sender.Health:0}. This command was used {_meUses} time(s) since the plugin was enabled.");
    }

    /// <summary>
    /// <c>llthrow</c> from any source: the exception is logged with the plugin name and the sender gets a red reply.
    /// </summary>
    [Command("llthrow", CommandType.All, Description = "Throws to test command exception handling.")]
    public static void Throw(CommandContext ctx) =>
        throw new InvalidOperationException("Intentional test exception from an attribute command.");
}
