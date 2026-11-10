namespace LegacyLab.API.Events.EventArgs.Server;

/// <summary>
/// Raised before the server processes a Remote Admin query (panel or <c>/command</c> typed in the server console).
/// </summary>
/// <remarks>
/// Silent panel polls (<c>REQUEST_DATA ... SILENT</c>) and v9+ admin chat / internal queries (<c>@</c>, <c>$</c>) are not reported.
/// Setting <see cref="IsAllowed"/> to <see langword="false"/> stops the query and sends <see cref="Response"/> back to the sender.
/// </remarks>
public class RemoteAdminCommandExecutingEventArgs
{
    public RemoteAdminCommandExecutingEventArgs(Features.Wrappers.Player sender, string query, string command, string[] arguments)
    {
        Sender = sender;
        Query = query;
        Command = command;
        Arguments = arguments;
    }

    /// <summary>
    /// Gets the player that sent the query, or <see langword="null"/> when it came from the server console.
    /// </summary>
    public Features.Wrappers.Player Sender { get; }

    /// <summary>
    /// Gets the raw query.
    /// </summary>
    public string Query { get; }

    /// <summary>
    /// Gets the upper-cased command name (first word of the query).
    /// </summary>
    public string Command { get; }

    /// <summary>
    /// Gets the words after the command name.
    /// </summary>
    public string[] Arguments { get; }

    public bool IsAllowed { get; set; } = true;

    /// <summary>
    /// Gets or sets the reply sent to the sender when <see cref="IsAllowed"/> is <see langword="false"/>.
    /// </summary>
    public string Response { get; set; } = "Action cancelled by plugin.";

    /// <summary>
    /// Gets or sets a value indicating whether the reply is shown as a success (green) instead of a failure.
    /// </summary>
    public bool IsSuccess { get; set; }
}
