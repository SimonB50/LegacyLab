using System;
using System.Text.RegularExpressions;

using LegacyLab.API.Events.Patches.Server;

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// Running server console and Remote Admin commands from plugins.
/// </summary>
public static partial class Server
{
    // "BC#Done!" -> "Done!": Remote Admin replies start with the program name.
    private static readonly Regex ProgramPrefix = new(@"^[A-Za-z0-9_:\-]+#", RegexOptions.Multiline);

#if SERVER_LE_8
    // v5-v8 append a log type to some messages, e.g. "Failed to force start.LOGTYPE14".
    private static readonly Regex LogTypeSuffix = new(@"LOGTYPE-?\d+");
#endif

    /// <summary>
    /// Runs a command as if it was typed into the server console and returns what it printed. Plugin events
    /// (<c>ConsoleCommandExecuting</c>) and <c>[Command]</c> console commands apply as usual. On v9+ a command
    /// starting with <c>/</c> runs as a Remote Admin command; prefer <see cref="ExecuteRemoteAdminCommand(string)"/>,
    /// which works on every version.
    /// </summary>
    /// <remarks>
    /// Must be called on the main thread; from other threads use <see cref="ExecuteCommand(string, Action{string})"/>.
    /// Only output printed while the command runs is returned, not output of work it schedules for later; anything
    /// else logged during the command (e.g. by plugins) is included too. What the
    /// command prints still reaches the server console, except on v5-v7, where the console prints a typed command's
    /// result itself: there the result is only returned.
    /// </remarks>
    /// <param name="command">The command line, e.g. <c>"roundrestart"</c>.</param>
    /// <returns>The output (lines separated by <c>\n</c>), or an empty string if the command printed nothing.</returns>
    /// <exception cref="ArgumentException"><paramref name="command"/> is empty.</exception>
    /// <exception cref="InvalidOperationException">Called from a thread other than the main thread.</exception>
    public static string ExecuteCommand(string command)
    {
        command = PrepareCommand(command, false);
        EnsureMainThread();

        string returned;
        string captured;
        CommandOutputCapture.Begin();
        try
        {
            returned = RunConsoleCommand(command);
        }
        finally
        {
            captured = CommandOutputCapture.End();
        }

#if SERVER_LE_8
        // The legacy console collects everything a command printed and returns it; only part of it reaches AddLog.
        return Merge(returned != null ? LogTypeSuffix.Replace(returned, string.Empty) : null, captured);
#else
        // v9+ commands print their output; the return value adds what was not printed (central server "!" commands,
        // plugin responses, or the answer when a plugin logged something while the command ran).
        return Merge(captured, returned);
#endif
    }

    /// <summary>
    /// Runs a server console command from any thread (see <see cref="ExecuteCommand(string)"/>). The command runs on the
    /// main thread (immediately when called on it, otherwise in the next frame), and <paramref name="onResult"/> is
    /// called there with the output. If the command throws, the result is the error message.
    /// </summary>
    /// <param name="command">The command line.</param>
    /// <param name="onResult">Receives the output on the main thread; may be <see langword="null"/>.</param>
    /// <exception cref="ArgumentException"><paramref name="command"/> is empty.</exception>
    public static void ExecuteCommand(string command, Action<string> onResult)
    {
        command = PrepareCommand(command, false);
        RunOnMainThread(() => ExecuteCommand(command), onResult);
    }

    /// <summary>
    /// Runs a Remote Admin command as the server (full permissions) and returns its replies, without the leading
    /// program name (<c>"BC#Done!"</c> becomes <c>"Done!"</c>). Plugin events (<c>RemoteAdminCommandExecuting</c>),
    /// <c>[Command]</c> Remote Admin commands and <see cref="RegisterRaCommand"/> programs apply as usual. A leading
    /// <c>/</c> is optional.
    /// </summary>
    /// <remarks>
    /// <para>Must be called on the main thread; from other threads use
    /// <see cref="ExecuteRemoteAdminCommand(string, Action{string})"/>.</para>
    /// <para>v5-v8 have no Remote Admin for the server console: the command runs through the host's Remote Admin
    /// processor and its text replies are collected (permission checks pass). Replies that are not text, such as the
    /// player list sent to the Remote Admin panel, are not returned there.</para>
    /// </remarks>
    /// <param name="command">The command, e.g. <c>"bc 5 Hello"</c>.</param>
    /// <returns>The replies (separated by <c>\n</c>), or an empty string.</returns>
    /// <exception cref="ArgumentException"><paramref name="command"/> is empty.</exception>
    /// <exception cref="InvalidOperationException">Called from a thread other than the main thread, or the server is not
    /// running yet.</exception>
    public static string ExecuteRemoteAdminCommand(string command)
    {
        command = PrepareCommand(command, true);
        EnsureMainThread();

        string returned = null;
        string captured;
#if SERVER_LE_8
        global::RemoteAdmin.QueryProcessor host = PlayerManager.localPlayer != null
            ? PlayerManager.localPlayer.GetComponent<global::RemoteAdmin.QueryProcessor>()
            : null;
        if (host == null)
            throw new InvalidOperationException("The server is not running yet (no host player).");

        global::RemoteAdmin.QueryProcessor previous = CommandOutputCapture.HostProcessor;
        CommandOutputCapture.HostProcessor = host;
        CommandOutputCapture.Begin();
        try
        {
            host.ProcessQuery(command);
        }
        finally
        {
            captured = CommandOutputCapture.End();
            CommandOutputCapture.HostProcessor = previous;
        }
#else
#if SERVER_LE_11
        ServerConsoleSender sender = ServerConsole._scs;
#else
        ServerConsoleSender sender = ServerConsole.Scs;
#endif
        if (sender == null)
            throw new InvalidOperationException("The server console is not running yet.");

        CommandOutputCapture.Begin();
        try
        {
#if SERVER_LE_11
            global::RemoteAdmin.CommandProcessor.ProcessQuery(command, sender);
#else
            returned = global::RemoteAdmin.CommandProcessor.ProcessQuery(command, sender);
#endif
        }
        finally
        {
            captured = CommandOutputCapture.End();
        }
#endif

        return Merge(
            captured != null ? ProgramPrefix.Replace(captured, string.Empty) : null,
            returned != null ? ProgramPrefix.Replace(returned, string.Empty) : null);
    }

    /// <summary>
    /// Runs a Remote Admin command from any thread (see <see cref="ExecuteRemoteAdminCommand(string)"/>). The command
    /// runs on the main thread (immediately when called on it, otherwise in the next frame), and
    /// <paramref name="onResult"/> is called there with the replies. If the command throws, the result is the error
    /// message.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <param name="onResult">Receives the replies on the main thread; may be <see langword="null"/>.</param>
    /// <exception cref="ArgumentException"><paramref name="command"/> is empty.</exception>
    public static void ExecuteRemoteAdminCommand(string command, Action<string> onResult)
    {
        command = PrepareCommand(command, true);
        RunOnMainThread(() => ExecuteRemoteAdminCommand(command), onResult);
    }

    private static string RunConsoleCommand(string command)
    {
#if SERVER_GE_10 && SERVER_LE_11
        return ServerConsole.EnterCommand(command, out ConsoleColor _);
#else
        return ServerConsole.EnterCommand(command);
#endif
    }

    private static string PrepareCommand(string command, bool remoteAdmin)
    {
        command = command?.Trim() ?? string.Empty;
        if (remoteAdmin && command.StartsWith("/", StringComparison.Ordinal))
            command = command.Substring(1).TrimStart();

        if (command.Length == 0)
            throw new ArgumentException("The command is empty.", nameof(command));

        return command;
    }

    private static void EnsureMainThread()
    {
        if (!Timing.IsMainThread)
        {
            throw new InvalidOperationException(
                "Commands must run on the main thread. Use the overload with a callback from other threads.");
        }
    }

    private static void RunOnMainThread(Func<string> execute, Action<string> onResult)
    {
        if (Timing.IsMainThread)
            Deliver(execute, onResult);
        else
            Timing.RunOnMainThread(() => Deliver(execute, onResult));
    }

    private static void Deliver(Func<string> execute, Action<string> onResult)
    {
        string result;
        try
        {
            result = execute();
        }
        catch (Exception ex)
        {
            ConsoleLogger.Error($"Command execution failed: {ex}");
            result = "Command execution failed: " + ex.Message;
        }

        if (onResult == null)
            return;

        try
        {
            onResult(result);
        }
        catch (Exception ex)
        {
            ConsoleLogger.Error($"Command result callback failed: {ex}");
        }
    }

    // The first text, plus the second one unless it is already part of it.
    private static string Merge(string first, string second)
    {
        first = IsBlank(first) ? string.Empty : first.Trim();
        second = IsBlank(second) ? string.Empty : second.Trim();
        if (second.Length == 0 || first.IndexOf(second, StringComparison.Ordinal) >= 0)
            return first;

        return first.Length == 0 ? second : first + "\n" + second;
    }

    private static bool IsBlank(string text) => text == null || text.Trim().Length == 0;
}
