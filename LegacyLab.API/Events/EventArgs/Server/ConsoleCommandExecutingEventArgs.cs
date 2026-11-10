namespace LegacyLab.API.Events.EventArgs.Server;

/// <summary>
/// Raised before a command typed in the server console (or sent through the console socket) is executed.
/// </summary>
/// <remarks>
/// On v9+ a <c>/command</c> is afterwards forwarded to Remote Admin and also raises
/// <see cref="RemoteAdminCommandExecutingEventArgs"/>. Setting <see cref="IsAllowed"/> to <see langword="false"/>
/// skips the command and prints <see cref="Response"/> instead.
/// </remarks>
public class ConsoleCommandExecutingEventArgs
{
    public ConsoleCommandExecutingEventArgs(string query, string command, string[] arguments)
    {
        Query = query;
        Command = command;
        Arguments = arguments;
    }

    /// <summary>
    /// Gets the raw command line.
    /// </summary>
    public string Query { get; }

    /// <summary>
    /// Gets the first word of the command line, as typed.
    /// </summary>
    public string Command { get; }

    /// <summary>
    /// Gets the words after the command name.
    /// </summary>
    public string[] Arguments { get; }

    public bool IsAllowed { get; set; } = true;

    /// <summary>
    /// Gets or sets the text returned to the console when <see cref="IsAllowed"/> is <see langword="false"/>.
    /// </summary>
    public string Response { get; set; } = "Action cancelled by plugin.";
}
