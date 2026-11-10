namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// Raised before a command a player typed in their game console (<c>.command</c>) is executed. Available on v8+.
/// </summary>
/// <remarks>
/// On v8-v10 the game itself has no player console commands (every query answers "Command not found."), so this event
/// is the way to implement them: set <see cref="IsAllowed"/> to <see langword="false"/>, put the answer in
/// <see cref="Response"/> and set <see cref="IsSuccess"/>.
/// </remarks>
public class PlayerConsoleCommandExecutingEventArgs
{
    public PlayerConsoleCommandExecutingEventArgs(Features.Wrappers.Player player, string query, string command, string[] arguments)
    {
        Player = player;
        Query = query;
        Command = command;
        Arguments = arguments;
    }

    public Features.Wrappers.Player Player { get; }

    /// <summary>
    /// Gets the raw query (without the leading dot).
    /// </summary>
    public string Query { get; }

    /// <summary>
    /// Gets the first word of the query, as typed.
    /// </summary>
    public string Command { get; }

    /// <summary>
    /// Gets the words after the command name.
    /// </summary>
    public string[] Arguments { get; }

    public bool IsAllowed { get; set; } = true;

    /// <summary>
    /// Gets or sets the text sent to the player's console when <see cref="IsAllowed"/> is <see langword="false"/>.
    /// </summary>
    public string Response { get; set; } = "Action cancelled by plugin.";

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="Response"/> is shown in green instead of red.
    /// </summary>
    public bool IsSuccess { get; set; }
}
