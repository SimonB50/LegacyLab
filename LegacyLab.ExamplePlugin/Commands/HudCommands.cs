using System;

using LegacyLab.API.Events.Patches.RemoteAdmin;
using LegacyLab.API.Features.Commands;
using LegacyLab.API.Features.Hud;
using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.ExamplePlugin;

public partial class ExamplePlugin
{
    private const string HudIdPrefix = "ExamplePlugin.";

    /// <summary>
    /// Rich-text variants used by "TESTHUD probe" to find out which TextMeshPro tags the client displays in hints.
    /// </summary>
    private static readonly string[] ProbeTexts =
    {
        // Screen-edge round 2 (v10/v11 client): negative margins are ignored; negative <pos>/<space>/<indent> work on the
        // left; a trailing <space> is ignored for right alignment (trailing whitespace), so it is followed by an
        // invisible character. Each probe should end ~20 px from the screen edge on a 16:9 screen.
        "<align=right>Probe 1: RIGHT space + transparent dot (color)<space=-340><color=#00000000>.</color>",
        "<align=right>Probe 2: RIGHT space + transparent dot (alpha)<space=-340><alpha=#00>.<alpha=#FF>",
        "<align=right>Probe 3: RIGHT space + zero-width space<space=-340>​",
        "<align=right><line-height=0.001><voffset=300>Probe 4: RIGHT, HUD line format (as rendered)<space=-340><color=#00000000>.</color>\n</voffset>",
        "<align=left><line-height=0.001><voffset=300><pos=-340>Probe 5: LEFT, HUD line format (as rendered)\n</voffset>",
        "<line-height=0.001><voffset=1000>P</voffset><size=25><align=left><line-height=0.001><voffset=465><pos=-340>Probe 6: full layout LEFT\n</voffset></align><align=right><line-height=0.001><voffset=465>Probe 6: full layout RIGHT<space=-340><color=#00000000>.</color>\n</voffset></align></size><line-height=0.001><voffset=-1000>P</voffset>",
    };

    private static readonly DynamicHintElement GlobalClock = new(_ => $"<color=#9ad>Server time {DateTime.Now:HH:mm:ss}</color>", 1f)
    {
        Id = HudIdPrefix + "Clock",
        Y = 40,
        FontSize = 22,
    };

    /// <summary>
    /// Custom Remote Admin command demonstrating the HUD (hint framework): positioned, timed, dynamic and global
    /// elements, and merging of plain hints.
    /// <para>
    /// Usage: TESTHUD &lt;PlayerId&gt; &lt;demo|text|timed|dynamic|global|gamehint|remove|clear|status&gt; [Text]
    /// </para>
    /// </summary>
    /// <param name="context">The command context.</param>
    [Command("TESTHUD", CommandType.RemoteAdmin, Aliases = new[] { "thud" }, Permission = "exampleplugin.hud", Description = "Tests the HUD hint framework (demo, text, timed, dynamic, global, gamehint, remove, clear, status, debug, raw, plain, probe).", Usage = "%player% demo/text/timed/dynamic/global/gamehint/remove/clear/status/debug/raw/plain/probe [Text]")]
    private void OnTestHudCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

        const string usage =
            "Usage: TESTHUD <PlayerId> <Subcommand> [Text]\n" +
            "  demo              - Adds sample elements in three screen corners\n" +
            "  text <Text>       - Adds/replaces a static element (id ExamplePlugin.Text)\n" +
            "  timed <Text>      - Shows an element for 5 seconds\n" +
            "  dynamic           - Adds a live HP/role element refreshed every 0.5s\n" +
            "  global            - Toggles a clock shown on every player's HUD\n" +
            "  gamehint <Text>   - Sends a plain Player.ShowHint (merged into the HUD)\n" +
            "  remove <Id>       - Removes an element by id (without the ExamplePlugin. prefix)\n" +
            "  clear             - Removes all elements from the target HUDs\n" +
            "  status            - Lists the target HUD elements\n" +
            "  debug             - Shows the HUD state (update loop, last render, last send, errors)\n" +
            "  raw               - Sends the rendered HUD text as a normal 10 s hint (is the text displayable?)\n" +
            "  plain             - Sends a plain text with the HUD's long duration (is the duration accepted?)\n" +
            "  probe             - Shows the 10 rich-text features the HUD needs (4 s each), to check a client version";

        if (!PlayerHud.IsSupported)
        {
            ctx.Reply("The HUD is not available on this game version (requires v8+).", false);
            return;
        }

        string action = !string.IsNullOrEmpty(ctx.XValue) ? ctx.XValue.Trim().ToLowerInvariant() : "status";
        string text = !string.IsNullOrEmpty(ctx.Reason) ? ctx.Reason.Trim() : "Hello from <color=yellow>LegacyLab</color> HUD!";

        if (action == "global")
        {
            bool shown = PlayerHud.Global.Contains(GlobalClock);
            if (shown)
                PlayerHud.Global.Remove(GlobalClock);
            else
                PlayerHud.Global.Add(GlobalClock);

            ctx.Reply($"Global clock {(shown ? "removed" : "added")}.", true);
            return;
        }

        if (ctx.Targets == null || ctx.Targets.Count == 0)
        {
            ctx.Reply(usage, false);
            return;
        }

        foreach (Player target in ctx.Targets)
        {
            PlayerHud hud = target.Hud;

            switch (action)
            {
                case "demo":
                    hud.Add(new TextHintElement("<b>Top left</b>\nsecond line") { Id = HudIdPrefix + "TopLeft", X = 20, Y = 20, Alignment = HintAlignment.Left });
                    hud.Add(new TextHintElement("<color=red>Top right</color>") { Id = HudIdPrefix + "TopRight", X = 20, Y = 20, Alignment = HintAlignment.Right });
                    hud.Add(new TextHintElement("Bottom center, larger") { Id = HudIdPrefix + "Bottom", Y = 1060, FontSize = 30, VerticalAlign = HintVerticalAlign.Bottom });
                    break;

                case "text":
                    hud.Add(new TextHintElement(text) { Id = HudIdPrefix + "Text", Y = 300, FontSize = 28 });
                    break;

                case "timed":
                    hud.Show(new TextHintElement(text) { Id = HudIdPrefix + "Timed", Y = 400 }, 5f);
                    break;

                case "dynamic":
                    hud.Add(new DynamicHintElement(p => $"HP: <color=green>{p.Health:0}</color> | Role: {p.RoleType}", 0.5f)
                    {
                        Id = HudIdPrefix + "Stats",
                        Y = 1000,
                        X = 20,
                        Alignment = HintAlignment.Left,
                        VerticalAlign = HintVerticalAlign.Bottom,
                    });
                    break;

                case "gamehint":
                    target.ShowHint(text, 5f);
                    break;

                case "remove":
                    hud.Remove(HudIdPrefix + text);
                    break;

                case "clear":
                    hud.Clear();
                    break;

                case "status":
                    ctx.Reply($"{target.Nickname} [{PlayerHud.Mode} mode]: {hud.Count} element(s): {DescribeElements(hud)}", true);
                    continue;

                case "debug":
                    ctx.Reply($"[{target.Nickname}]\n{hud.GetDiagnostics()}", true);
                    continue;

                case "raw":
                    string rendered = hud.RenderedText;
                    bool rawSent = !string.IsNullOrEmpty(rendered) && hud.ShowRaw(rendered, 10f);
                    string rawReply = rawSent
                        ? $"Sent the rendered HUD text ({rendered.Length} chars) to {target.Nickname} as a 10 s hint."
                        : $"Nothing to send for {target.Nickname} (render is empty or sending failed) - see TESTHUD {target.Id} debug.";
                    ctx.Reply(rawReply, rawSent);
                    continue;

                case "probe":
                    hud.ShowRawSequence(ProbeTexts, 4f);
                    ctx.Reply($"Showing {ProbeTexts.Length} probes to {target.Nickname}, 4 s each. Note which numbers appear and where.", true);
                    continue;

                case "plain":
                    bool plainSent = hud.ShowRaw("<color=yellow>Plain HUD send test</color>", 99999f);
                    ctx.Reply(plainSent ? $"Sent a plain text with a 99999 s duration to {target.Nickname}." : "Sending failed - see debug.", plainSent);
                    continue;

                default:
                    ctx.Reply(usage, false);
                    return;
            }
        }

        if (action != "status")
            ctx.Reply($"TESTHUD {action} applied to {ctx.Targets.Count} player(s).", true);
    }

    private static string DescribeElements(PlayerHud hud)
    {
        if (hud.Count == 0)
            return "-";

        string[] ids = new string[hud.Count];
        for (int i = 0; i < hud.Count; i++)
            ids[i] = hud.Elements[i].Id ?? hud.Elements[i].GetType().Name;

        return string.Join(", ", ids);
    }
}
