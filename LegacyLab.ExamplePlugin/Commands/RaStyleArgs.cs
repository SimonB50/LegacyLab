using System.Collections.Generic;

using LegacyLab.API.Features.Commands;

using Player = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.ExamplePlugin;

/// <summary>
/// Splits a <see cref="CommandContext"/> the way Remote Admin hooks do (<c>COMMAND [ids] [value] [reason...]</c>), so
/// the test commands (written for <c>Hooks.Register</c>) keep their argument handling after moving to
/// <see cref="CommandAttribute"/>.
/// </summary>
internal sealed class RaStyleArgs
{
    private readonly CommandContext _context;

    public RaStyleArgs(CommandContext context)
    {
        _context = context;
        Sender = context.Sender;

        // Arguments as the hooks saw them: the command name first.
        Arguments = new string[context.Arguments.Length + 1];
        Arguments[0] = context.UsedName;
        context.Arguments.CopyTo(Arguments, 1);

        // When the first argument is a list of player ids (e.g. "2.5"), it names the targets.
        Targets = ParseTargets(context.GetArgument(0));
        int valueIndex = Targets.Count > 0 ? 1 : 0;
        XValue = context.GetArgument(valueIndex, string.Empty);
        Reason = context.GetText(valueIndex + 1);
    }

    /// <summary>
    /// Gets the player who ran the command, or <see langword="null"/> for the server console.
    /// </summary>
    public Player Sender { get; }

    /// <summary>
    /// Gets the players named by the first argument (dot-separated ids), or an empty list.
    /// </summary>
    public List<Player> Targets { get; }

    /// <summary>
    /// Gets the first argument after the targets (or the first argument when there are none).
    /// </summary>
    public string XValue { get; }

    /// <summary>
    /// Gets the remaining arguments joined with spaces.
    /// </summary>
    public string Reason { get; }

    /// <summary>
    /// Gets the command name followed by its arguments.
    /// </summary>
    public string[] Arguments { get; }

    public void Reply(string message, bool success = true) => _context.Reply(message, success);

    private static List<Player> ParseTargets(string argument)
    {
        var targets = new List<Player>();
        if (string.IsNullOrEmpty(argument))
            return targets;

        foreach (string part in argument.Split('.'))
        {
            if (!int.TryParse(part, out int id))
                return new List<Player>();

            Player player = Player.Get(id);
            if (player != null && !targets.Contains(player))
                targets.Add(player);
        }

        return targets;
    }
}
