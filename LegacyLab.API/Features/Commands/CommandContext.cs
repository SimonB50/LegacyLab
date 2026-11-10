using System;
using System.Collections.Generic;

using Player = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Features.Commands;

/// <summary>
/// Everything a command method needs: who ran it, from where, its arguments, and how to answer.
/// </summary>
public sealed class CommandContext
{
    internal CommandContext(CommandInfo command, CommandType source, Player sender, string usedName, string[] arguments, string rawQuery)
    {
        Command = command;
        Source = source;
        Sender = sender;
        UsedName = usedName;
        Arguments = arguments ?? new string[0];
        RawQuery = rawQuery;
    }

    /// <summary>
    /// Gets the player who ran the command, or <see langword="null"/> for the server console.
    /// </summary>
    public Player Sender { get; }

    /// <summary>
    /// Gets a value indicating whether the server console ran the command.
    /// </summary>
    public bool IsServerConsole => Sender == null;

    /// <summary>
    /// Gets where the command was typed (a single flag).
    /// </summary>
    public CommandType Source { get; }

    /// <summary>
    /// Gets the name or alias that was typed, as typed.
    /// </summary>
    public string UsedName { get; }

    /// <summary>
    /// Gets the words after the command name.
    /// </summary>
    public string[] Arguments { get; }

    /// <summary>
    /// Gets the full command line.
    /// </summary>
    public string RawQuery { get; }

    /// <summary>
    /// Gets the registered command.
    /// </summary>
    public CommandInfo Command { get; }

    internal string ResponseText { get; private set; }

    internal bool ResponseSuccess { get; private set; } = true;

    /// <summary>
    /// Sets the answer shown to the sender (Remote Admin panel, server console or player console). Calling it again
    /// replaces the previous answer.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="success">Whether it is shown as a success (green) or a failure (red).</param>
    public void Reply(string message, bool success = true)
    {
        ResponseText = message;
        ResponseSuccess = success;
    }

    /// <summary>
    /// Answers with the command's usage (as a failure).
    /// </summary>
    public void ReplyUsage() =>
        Reply(string.IsNullOrEmpty(Command.Usage) ? $"Usage: {Command.Name}" : $"Usage: {Command.Name} {Command.Usage}", false);

    /// <summary>
    /// Gets the argument at <paramref name="index"/>, or <paramref name="fallback"/> if it is missing.
    /// </summary>
    /// <param name="index">The argument index.</param>
    /// <param name="fallback">The value when the argument is missing.</param>
    /// <returns>The argument.</returns>
    public string GetArgument(int index, string fallback = null) =>
        index >= 0 && index < Arguments.Length ? Arguments[index] : fallback;

    /// <summary>
    /// Joins the arguments from <paramref name="startIndex"/> on with spaces (e.g. a message or a reason).
    /// </summary>
    /// <param name="startIndex">The first argument to include.</param>
    /// <returns>The text, or an empty string.</returns>
    public string GetText(int startIndex) =>
        startIndex >= 0 && startIndex < Arguments.Length
            ? string.Join(" ", Arguments, startIndex, Arguments.Length - startIndex)
            : string.Empty;

    /// <summary>
    /// Resolves the players named by the argument at <paramref name="index"/>: player ids separated by dots (as sent by
    /// the Remote Admin panel, e.g. <c>2.5.7</c>), <c>*</c> for everyone, or (part of) a nickname.
    /// </summary>
    /// <param name="index">The argument index.</param>
    /// <returns>The players found (possibly none).</returns>
    public List<Player> GetPlayers(int index)
    {
        var result = new List<Player>();
        string argument = GetArgument(index);
        if (string.IsNullOrEmpty(argument))
            return result;

        if (argument == "*")
        {
            foreach (Player player in Player.List)
            {
                if (player != null && !player.IsHost)
                    result.Add(player);
            }

            return result;
        }

        bool anyId = false;
        foreach (string part in argument.Split('.'))
        {
            if (!int.TryParse(part, out int id))
                continue;

            anyId = true;
            Player player = Player.Get(id);
            if (player != null && !result.Contains(player))
                result.Add(player);
        }

        if (anyId)
            return result;

        foreach (Player player in Player.List)
        {
            if (player != null && !player.IsHost && player.Nickname != null
                && player.Nickname.IndexOf(argument, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                result.Add(player);
            }
        }

        return result;
    }
}
