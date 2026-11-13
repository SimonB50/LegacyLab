using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

using LegacyLab.API.Enums;
using LegacyLab.API.Features.Commands;
using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.ExamplePlugin;

public partial class ExamplePlugin
{
    private const string EffectsUsage = "EFFECTS [PlayerIds] list | active | enable <effect> [seconds] [add] | set <effect> <intensity> [seconds] | time <effect> <seconds> [add] | disable <effect> | clear";

    [Command("EFFECTS", CommandType.RemoteAdmin, Aliases = new[] { "fx" }, Description = "Tests status effects (v9+). Without ids it targets you.", Usage = "[PlayerIds] list | active | enable <effect> [seconds] [add] | set <effect> <intensity> [seconds] | time <effect> <seconds> [add] | disable <effect> | clear")]
    private void OnEffectsCommand(CommandContext context)
    {
        if (!Player.SupportsEffects)
        {
            context.Reply("[EFFECTS] Status effects do not exist on this game version (v9+).", false);
            return;
        }

        var ctx = new RaStyleArgs(context);
        List<Player> targets = ctx.Targets.Count > 0 ? ctx.Targets : new List<Player>();
        if (targets.Count == 0 && ctx.Sender != null)
            targets.Add(ctx.Sender);

        if (targets.Count == 0)
        {
            ctx.Reply("Usage: " + EffectsUsage, false);
            return;
        }

        string action = string.IsNullOrEmpty(ctx.XValue) ? "active" : ctx.XValue.Trim().ToLowerInvariant();
        string[] args = string.IsNullOrEmpty(ctx.Reason) ? new string[0] : ctx.Reason.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        Player first = targets[0];

        switch (action)
        {
            case "list":
            {
                List<StatusEffect> effects = first.Effects;
                StringBuilder sb = new();
                foreach (StatusEffect effect in effects)
                    sb.Append(effect.Name).Append(effect.Type == EffectType.None ? " (not in EffectType)" : string.Empty).Append(effect.IsEnabled ? " [ON]" : string.Empty).Append(", ");

                ctx.Reply($"[EFFECTS] {effects.Count} effect(s) on this version: {sb.ToString().TrimEnd(',', ' ')}", true);
                return;
            }

            case "active":
                ctx.Reply(DescribeEffects(targets), true);
                return;

            case "clear":
                foreach (Player target in targets)
                    target.DisableAllEffects();

                ctx.Reply("[EFFECTS] Cleared.\n" + DescribeEffects(targets), true);
                return;
        }

        if (args.Length == 0 || first.GetEffect(args[0]) == null)
        {
            ctx.Reply(args.Length == 0 ? "Usage: " + EffectsUsage : $"[EFFECTS] Effect '{args[0]}' does not exist on this version (see EFFECTS list).", false);
            return;
        }

        float seconds = 0f;
        byte intensity = 1;
        bool add = args.Length > 0 && string.Equals(args[args.Length - 1], "add", StringComparison.OrdinalIgnoreCase);
        switch (action)
        {
            case "enable":
                if (args.Length > 1 && !(add && args.Length == 2) && !TryParseSeconds(args[1], out seconds))
                {
                    ctx.Reply("Usage: EFFECTS [PlayerIds] enable <effect> [seconds] [add]", false);
                    return;
                }

                break;

            case "set":
                if (args.Length < 2 || !byte.TryParse(args[1], out intensity) || (args.Length > 2 && !TryParseSeconds(args[2], out seconds)))
                {
                    ctx.Reply("Usage: EFFECTS [PlayerIds] set <effect> <intensity 0-255> [seconds]", false);
                    return;
                }

                break;

            case "time":
                if (args.Length < 2 || !TryParseSeconds(args[1], out seconds))
                {
                    ctx.Reply("Usage: EFFECTS [PlayerIds] time <effect> <seconds> [add]", false);
                    return;
                }

                break;

            case "disable":
                break;

            default:
                ctx.Reply("Usage: " + EffectsUsage, false);
                return;
        }

        int ok = 0;
        foreach (Player target in targets)
        {
            StatusEffect effect = target.GetEffect(args[0]);
            if (effect == null)
                continue;

            bool result;
            switch (action)
            {
                case "enable":
                    result = effect.Type != EffectType.None ? target.EnableEffect(effect.Type, seconds, add) : EnableRaw(effect, seconds, add);
                    break;

                case "set":
                    result = effect.Type != EffectType.None ? target.SetEffect(effect.Type, intensity, seconds) : EnableRaw(effect, seconds, false, intensity);
                    break;

                case "time":
                    result = effect.SetDuration(seconds, add);
                    break;

                default:
                    effect.Disable();
                    result = !effect.IsEnabled;
                    break;
            }

            if (result)
                ok++;
        }

        ctx.Reply($"[EFFECTS] {action} {args[0]}: OK for {ok}/{targets.Count} player(s).\n" + DescribeEffects(targets), ok > 0);
    }

    private static bool EnableRaw(StatusEffect effect, float seconds, bool add, byte intensity = 1)
    {
        // Effects missing from EffectType still work through the wrapper itself.
        effect.Intensity = intensity;
        if (seconds > 0f)
            effect.SetDuration(seconds, add);

        return effect.IsEnabled == (intensity > 0);
    }

    private static bool TryParseSeconds(string text, out float value) =>
        float.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value >= 0f;

    private static string DescribeEffects(List<Player> players)
    {
        StringBuilder sb = new();
        foreach (Player player in players)
        {
            List<StatusEffect> active = player.ActiveEffects;
            sb.Append(player.Nickname).Append(": ");
            if (active.Count == 0)
                sb.Append("no active effects");

            for (int i = 0; i < active.Count; i++)
            {
                StatusEffect effect = active[i];
                if (i > 0)
                    sb.Append(", ");

                sb.Append(effect.Type != EffectType.None ? effect.Type.ToString() : effect.Name).Append(" x").Append(effect.Intensity);
                if (effect.TimeLeft > 0f)
                    sb.Append(" (").Append(effect.TimeLeft.ToString("0.0", CultureInfo.InvariantCulture)).Append(" s)");
            }

            sb.Append('\n');
        }

        return sb.ToString().TrimEnd();
    }
}
