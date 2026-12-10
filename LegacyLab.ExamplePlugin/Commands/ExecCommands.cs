using System;
using System.Threading;

using LegacyLab.API.Features;
using LegacyLab.API.Features.Commands;

using Player = LegacyLab.API.Features.Wrappers.Player;
using Server = LegacyLab.API.Features.Wrappers.Server;

namespace LegacyLab.ExamplePlugin;

public partial class ExamplePlugin
{
    /// <summary>
    /// Tests <see cref="Server.ExecuteCommand(string)"/> and <see cref="Server.ExecuteRemoteAdminCommand(string)"/>:
    /// <c>EXEC console &lt;command&gt;</c>, <c>EXEC ra &lt;command&gt;</c>, and <c>EXEC thread console|ra &lt;command&gt;</c>
    /// (runs it from a background thread through the callback overloads).
    /// </summary>
    /// <param name="context">The command context.</param>
    [Command("EXEC", CommandType.RemoteAdmin, Description = "Runs a console or Remote Admin command and shows its output.", Usage = "console/ra/thread [console/ra] <command>")]
    private void OnExecCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);
        string[] args = ctx.Arguments ?? new string[0];
        string mode = args.Length > 1 ? args[1].ToLowerInvariant() : string.Empty;

        if (mode == "thread")
        {
            string target = args.Length > 2 ? args[2].ToLowerInvariant() : string.Empty;
            if ((target != "console" && target != "ra") || args.Length < 4)
            {
                ctx.Reply("Usage: EXEC thread console|ra <command>", false);
                return;
            }

            string threaded = string.Join(" ", args, 3, args.Length - 3);
            Player sender = ctx.Sender;
            Action<string> show = output => ShowExecOutput(sender, threaded, output);
            ThreadPool.QueueUserWorkItem(_ =>
            {
                if (target == "ra")
                    Server.ExecuteRemoteAdminCommand(threaded, show);
                else
                    Server.ExecuteCommand(threaded, show);
            });
            ctx.Reply($"[EXEC] Queued \"{threaded}\" from a background thread; the output goes to the server console and yours.", true);
            return;
        }

        if ((mode != "console" && mode != "ra") || args.Length < 3)
        {
            ctx.Reply("Usage: EXEC console|ra <command>, or EXEC thread console|ra <command>", false);
            return;
        }

        string command = string.Join(" ", args, 2, args.Length - 2);
        try
        {
            string output = mode == "ra" ? Server.ExecuteRemoteAdminCommand(command) : Server.ExecuteCommand(command);
            ctx.Reply($"[EXEC] {mode} \"{command}\":\n{(output.Length == 0 ? "(no output)" : output)}", true);
        }
        catch (Exception ex)
        {
            ctx.Reply($"[EXEC] Failed: {ex.Message}", false);
        }
    }

    private static void ShowExecOutput(Player player, string command, string output)
    {
        string message = $"[EXEC] \"{command}\" (thread {Thread.CurrentThread.ManagedThreadId}):\n{(output.Length == 0 ? "(no output)" : output)}";
        ConsoleLogger.Info(message, "ExamplePlugin");
        player?.SendConsoleMessage(message, "green");
    }
}
