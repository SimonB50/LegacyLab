using System;
using System.Collections.Generic;
using System.Text;

using LegacyLab.API.Enums;
using LegacyLab.API.Enums.Plugin;
using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.Patches.RemoteAdmin;
using LegacyLab.API.Features;
using LegacyLab.API.Features.Commands;
using LegacyLab.API.Features.Wrappers;
using LegacyLab.API.Loader.Plugin;

using Decontamination = LegacyLab.API.Features.Wrappers.Decontamination;
using Door = LegacyLab.API.Features.Wrappers.Door;
using Elevator = LegacyLab.API.Features.Wrappers.Elevator;
using Intercom = LegacyLab.API.Features.Wrappers.Intercom;
using Map = LegacyLab.API.Features.Wrappers.Map;
using Respawn = LegacyLab.API.Features.Wrappers.Respawn;
using Room = LegacyLab.API.Features.Wrappers.Room;
using Round = LegacyLab.API.Features.Wrappers.Round;
using TeslaGate = LegacyLab.API.Features.Wrappers.TeslaGate;
using Warhead = LegacyLab.API.Features.Wrappers.Warhead;

namespace LegacyLab.ExamplePlugin;

public partial class ExamplePlugin
{
    /// <summary>
    /// Custom Remote Admin command demonstrating global <see cref="Server.Broadcast"/>, <see cref="Server.ShowHint"/>,
    /// <see cref="Server.SendConsoleMessage"/>, and <see cref="Server.ClearBroadcasts"/> across v5–v13.
    /// <para>
    /// Usage: NOTIFY &lt;Hint|BC|Console|Clear&gt; &lt;Message&gt; &lt;Time&gt;
    /// </para>
    /// </summary>
    /// <param name="context">The command context.</param>
    [Command("NOTIFY", CommandType.RemoteAdmin, Aliases = new[] { "notifyall" }, Description = "Sends a global Hint, Broadcast, or Console message to the entire server.", Usage = "Hint/BC/Console/Clear Message Time")]
    private void OnNotifyCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

        const string usageText =
            "Usage: NOTIFY <Hint|BC|Console|Clear> <Message> <Time>\nExamples:\n" +
            "  NOTIFY BC Hello entire server! 5\n" +
            "  NOTIFY Hint Bottom screen hint for everyone! 4\n" +
            "  NOTIFY Console Message in ~ console! 5\n" +
            "  NOTIFY Clear";

        // Reconstruct full arguments after "NOTIFY" in case the first word matched a player name/id
        if (ctx.Arguments == null || ctx.Arguments.Length < 2)
        {
            ctx.Reply(usageText, false);
            return;
        }

        string mode = ctx.Arguments[1].Trim().ToLowerInvariant();
        if (mode == "clear")
        {
            Server.ClearBroadcasts();
            ctx.Reply("Cleared all server broadcasts.", true);
            return;
        }

        if (mode != "bc" && mode != "broadcast" && mode != "hint" && mode != "console")
        {
            ctx.Reply(usageText, false);
            return;
        }

        if (!TryParseMessageAndTime(ctx.Arguments, 2, out string message, out float duration))
        {
            ctx.Reply(usageText, false);
            return;
        }

        switch (mode)
        {
            case "bc":
            case "broadcast":
            {
                ushort seconds = (ushort)Math.Max(1, (int)Math.Ceiling(duration));
                Server.Broadcast(message, seconds);
                ctx.Reply($"Sent global broadcast ({seconds}s): \"{message}\"", true);
                break;
            }

            case "hint":
            {
                Server.ShowHint(message, duration);
                ctx.Reply($"Sent global hint ({duration:0.#}s): \"{message}\"", true);
                break;
            }

            case "console":
            {
                Server.SendConsoleMessage(message, "cyan");
                ctx.Reply($"Sent global console message: \"{message}\"", true);
                break;
            }
        }
    }

    /// <summary>
    /// Custom Remote Admin command demonstrating per-player <see cref="Player.Broadcast"/>, <see cref="Player.ShowHint"/>,
    /// <see cref="Player.SendConsoleMessage"/>, and <see cref="Player.ClearBroadcasts"/> across v5–v13.
    /// <para>
    /// Usage: PBC &lt;PlayerID&gt; &lt;Hint|BC|Console|Clear&gt; &lt;Message&gt; &lt;Time&gt;
    /// </para>
    /// </summary>
    /// <param name="context">The command context.</param>
    [Command("PBC", CommandType.RemoteAdmin, Aliases = new[] { "playernotify" }, Description = "Sends a Hint, Broadcast, or Console message to specific player(s).", Usage = "%player% Hint/BC/Console/Clear Message Time")]
    private void OnPbcCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

        const string usageText =
            "Usage: PBC <PlayerID> <Hint|BC|Console|Clear> <Message> <Time>\nExamples:\n" +
            "  PBC 1 BC Hello Player 1! 5\n" +
            "  PBC 1.2 Hint Secret hint for Players 1 & 2! 4\n" +
            "  PBC 1 Console Message in ~ console! 5\n" +
            "  PBC 1 Clear";

        if (ctx.Targets.Count == 0 || string.IsNullOrEmpty(ctx.XValue))
        {
            ctx.Reply(usageText, false);
            return;
        }

        string mode = ctx.XValue.Trim().ToLowerInvariant();
        if (mode == "clear")
        {
            foreach (Player target in ctx.Targets)
                target.ClearBroadcasts();

            ctx.Reply($"Cleared broadcasts for {ctx.Targets.Count} player(s).", true);
            return;
        }

        if (mode != "bc" && mode != "broadcast" && mode != "hint" && mode != "console")
        {
            ctx.Reply(usageText, false);
            return;
        }

        if (!TryParseMessageAndTime(ctx.Reason, out string message, out float duration))
        {
            ctx.Reply(usageText, false);
            return;
        }

        switch (mode)
        {
            case "bc":
            case "broadcast":
            {
                ushort seconds = (ushort)Math.Max(1, (int)Math.Ceiling(duration));
                foreach (Player target in ctx.Targets)
                    target.Broadcast(message, seconds);

                ctx.Reply($"Sent broadcast ({seconds}s) to {ctx.Targets.Count} player(s): \"{message}\"", true);
                break;
            }

            case "hint":
            {
                foreach (Player target in ctx.Targets)
                    target.ShowHint(message, duration);

                ctx.Reply($"Sent hint ({duration:0.#}s) to {ctx.Targets.Count} player(s): \"{message}\"", true);
                break;
            }

            case "console":
            {
                foreach (Player target in ctx.Targets)
                    target.SendConsoleMessage(message, "cyan");

                ctx.Reply($"Sent console message to {ctx.Targets.Count} player(s): \"{message}\"", true);
                break;
            }
        }
    }
}
