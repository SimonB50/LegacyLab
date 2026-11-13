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
    /// Example handler for intercepting the Remote Admin "GOD" command.
    /// Demonstrates how to use <see cref="RaContext"/> to filter targets or deny commands.
    /// </summary>
    /// <param name="ctx">The Remote Admin command context.</param>
    private void OnGodCommandExecuting(RaContext ctx)
    {
        ConsoleLogger.Info($"[{Name}] Remote Admin GOD command executed by {ctx.Sender?.Nickname} on {ctx.Targets.Count} player(s).");
    }

    /// <summary>
    /// Custom Remote Admin command demonstrating <see cref="DamageType"/> and <see cref="Player.Kill"/>.
    /// <para>
    /// Usage: KILLWITH &lt;PlayerId&gt; [DamageType|CustomReason]
    /// </para>
    /// Examples:
    /// <list type="bullet">
    ///   <item><description>KILLWITH 1 falldown</description></item>
    ///   <item><description>KILLWITH 1 tesla</description></item>
    ///   <item><description>KILLWITH 1 nuke</description></item>
    ///   <item><description>KILLWITH 1 scp049</description></item>
    ///   <item><description>KILLWITH 1 bleeding</description></item>
    ///   <item><description>KILLWITH 1 Struck by divine lightning (custom death reason)</description></item>
    /// </list>
    /// </summary>
    /// <param name="context">The command context.</param>
    [Command("KILLWITH", CommandType.RemoteAdmin, Aliases = new[] { "kw" }, Description = "Kills a player with a specific DamageType or custom reason.", Usage = "%player% DamageType/CustomReason")]
    private void OnKillWithCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

        if (ctx.Targets.Count == 0)
        {
            ctx.Reply("Usage: KILLWITH <PlayerId> [DamageType|CustomReason]\nExamples:\n  KILLWITH 1 falldown\n  KILLWITH 1 tesla\n  KILLWITH 1 nuke\n  KILLWITH 1 scp049\n  KILLWITH 1 Custom Reason Here", false);
            return;
        }

        // Combine XValue and Reason to get full argument string
        string input = string.IsNullOrEmpty(ctx.Reason)
            ? ctx.XValue
            : $"{ctx.XValue} {ctx.Reason}".Trim();

        if (string.IsNullOrEmpty(input))
        {
            input = "falldown";
        }

        DamageType damageType = ParseDamageType(input);

        int count = 0;
        foreach (var target in ctx.Targets)
        {
            if (damageType != null)
            {
                // Kill using mapped DamageType (Universal, Warhead, Recontainment, or ScpDamageHandler in v11)
                target.Kill(damageType);
            }
            else
            {
                // Kill using custom reason (supported across all versions via CustomReasonDamageHandler in v11)
                target.Kill(input);
            }

            count++;
        }

        string typeDisplay = damageType != null ? damageType.ToString() : $"\"{input}\" (Custom Reason)";
        ctx.Reply($"Successfully killed {count} player(s) with {typeDisplay}!", true);
        ConsoleLogger.Info($"[{Name}] Executed KILLWITH on {count} player(s) with {typeDisplay} by {ctx.Sender?.Nickname ?? "Server"}.");
    }

    /// <summary>
    /// Custom Remote Admin command demonstrating <see cref="DamageType"/> and <see cref="Player.Hurt"/>.
    /// <para>
    /// Usage: HURTWITH &lt;PlayerId&gt; &lt;Amount&gt; [DamageType|CustomReason]
    /// </para>
    /// Examples:
    /// <list type="bullet">
    ///   <item><description>HURTWITH 1 25 falldown</description></item>
    ///   <item><description>HURTWITH 1 50 e11</description></item>
    ///   <item><description>HURTWITH 1 15 Stung by angry bees</description></item>
    /// </list>
    /// </summary>
    /// <param name="context">The command context.</param>
    [Command("HURTWITH", CommandType.RemoteAdmin, Aliases = new[] { "hw" }, Description = "Deals damage to a player with a specific DamageType or custom reason.", Usage = "%player% Amount DamageType/CustomReason")]
    private void OnHurtWithCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

        if (ctx.Targets.Count == 0 || !float.TryParse(ctx.XValue, out float amount) || amount <= 0f)
        {
            ctx.Reply("Usage: HURTWITH <PlayerId> <Amount> [DamageType|CustomReason]\nExamples:\n  HURTWITH 1 25 falldown\n  HURTWITH 1 50 e11\n  HURTWITH 1 15 Stung by angry bees", false);
            return;
        }

        string input = string.IsNullOrEmpty(ctx.Reason) ? "falldown" : ctx.Reason.Trim();
        DamageType damageType = ParseDamageType(input);

        int count = 0;
        foreach (var target in ctx.Targets)
        {
            if (damageType != null)
            {
                // Hurt using DamageType, attributing attacker to the admin who executed the command
                target.Hurt(amount, damageType, ctx.Sender);
            }
            else
            {
                // Hurt using custom reason
                target.Hurt(amount, input, ctx.Sender);
            }

            count++;
        }

        string typeDisplay = damageType != null ? damageType.ToString() : $"\"{input}\" (Custom Reason)";
        ctx.Reply($"Successfully dealt {amount} damage to {count} player(s) with {typeDisplay}!", true);
        ConsoleLogger.Info($"[{Name}] Executed HURTWITH on {count} player(s) ({amount} dmg, {typeDisplay}) by {ctx.Sender?.Nickname ?? "Server"}.");
    }

    [Command("TESTPLAYER", CommandType.RemoteAdmin, Aliases = new[] { "tply" }, Description = "Tests Player wrapper properties (info, scale, hp, ahp, stamina, god, bypass, noclip, role, badge, nick).", Usage = "%player% info/scale/hp/ahp/stamina/god/bypass/noclip/role/badge/nick [Value]")]
    private void OnTestPlayerCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

        if (ctx.Targets.Count == 0)
        {
            ctx.Reply("Usage: TESTPLAYER <PlayerId> <info|scale|hp|ahp|stamina|god|bypass|noclip|role|badge|nick> [Value]", false);
            return;
        }

        string action = string.IsNullOrEmpty(ctx.XValue) ? "info" : ctx.XValue.Trim().ToLowerInvariant();
        string arg = string.IsNullOrEmpty(ctx.Reason) ? string.Empty : ctx.Reason.Trim();

        switch (action)
        {
            case "scale":
            case "size":
            {
                string[] parts = arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (!TryParseScale(parts, 0, out float sx, out float sy, out float sz))
                {
                    ctx.Reply("Usage: TESTPLAYER <PlayerId> scale <UniformScale | X Y Z>", false);
                    return;
                }

                foreach (Player target in ctx.Targets)
                    target.SetScale(sx, sy, sz);

                ctx.Reply($"Scaled {ctx.Targets.Count} player(s) to ({sx}, {sy}, {sz})!", true);
                break;
            }

            case "hp":
            case "health":
            {
                if (!float.TryParse(arg, out float hp))
                {
                    ctx.Reply("Usage: TESTPLAYER <PlayerId> hp <Amount>", false);
                    return;
                }

                foreach (Player target in ctx.Targets)
                    target.Health = hp;

                ctx.Reply($"Set Health of {ctx.Targets.Count} player(s) to {hp}!", true);
                break;
            }

            case "stamina":
            {
                if (!Player.SupportsStamina)
                {
                    ctx.Reply("Stamina does not exist on this game version (v10+; sprint is unlimited).", false);
                    return;
                }

                if (string.IsNullOrEmpty(arg))
                {
                    ctx.Reply($"{ctx.Targets[0].Nickname}: stamina {ctx.Targets[0].Stamina:0.#}%. Usage: TESTPLAYER <PlayerId> stamina <0-100>", true);
                    return;
                }

                if (!float.TryParse(arg.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float stamina))
                {
                    ctx.Reply("Usage: TESTPLAYER <PlayerId> stamina <0-100>", false);
                    return;
                }

                foreach (Player target in ctx.Targets)
                    target.Stamina = stamina;

                ctx.Reply($"Set stamina of {ctx.Targets.Count} player(s) to {stamina}% (first now {ctx.Targets[0].Stamina:0.#}%).", true);
                break;
            }

            case "ahp":
            {
                // ahp <amount> [limit] [decay] [efficacy] [sustain]  |  ahp set <amount>  |  ahp clear
                string[] parts = arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (!Player.SupportsArtificialHealth)
                {
                    ctx.Reply("AHP does not exist on this game version (v9+).", false);
                    return;
                }

                if (parts.Length >= 1 && parts[0].Equals("clear", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (Player target in ctx.Targets)
                        target.ClearArtificialHealth();

                    ctx.Reply($"Cleared AHP of {ctx.Targets.Count} player(s).", true);
                    return;
                }

                if (parts.Length >= 2 && parts[0].Equals("set", StringComparison.OrdinalIgnoreCase) && TryParseAhp(parts[1], out float setValue))
                {
                    foreach (Player target in ctx.Targets)
                        target.ArtificialHealth = setValue;

                    ctx.Reply($"Set AHP of {ctx.Targets.Count} player(s) to {setValue}.", true);
                    return;
                }

                if (parts.Length == 0 || !TryParseAhp(parts[0], out float amount))
                {
                    Player first = ctx.Targets[0];
                    ctx.Reply($"{first.Nickname}: AHP {first.ArtificialHealth:0.#}/{first.MaxArtificialHealth:0.#}. Usage: TESTPLAYER <PlayerId> ahp <amount> [limit] [decay] [efficacy 0-1] [sustain] | ahp set <amount> | ahp clear", false);
                    return;
                }

                float? limit = parts.Length > 1 && TryParseAhp(parts[1], out float l) ? l : null;
                float? decay = parts.Length > 2 && TryParseAhp(parts[2], out float d) ? d : null;
                float? efficacy = parts.Length > 3 && TryParseAhp(parts[3], out float e) ? e : null;
                float sustain = parts.Length > 4 && TryParseAhp(parts[4], out float s) ? s : 0f;

                foreach (Player target in ctx.Targets)
                    target.AddArtificialHealth(amount, limit, decay, efficacy, sustain);

                Player shown = ctx.Targets[0];
                ctx.Reply($"Added {amount} AHP to {ctx.Targets.Count} player(s) (limit={limit?.ToString() ?? "default"}, decay={decay?.ToString() ?? "default"}, efficacy={efficacy?.ToString() ?? "default"}, sustain={sustain}). {shown.Nickname} now has {shown.ArtificialHealth:0.#}/{shown.MaxArtificialHealth:0.#}.", true);
                break;
            }

            case "god":
            {
                foreach (Player target in ctx.Targets)
                    target.IsGodModeEnabled = !target.IsGodModeEnabled;

                ctx.Reply($"Toggled IsGodModeEnabled for {ctx.Targets.Count} player(s) (first={ctx.Targets[0].IsGodModeEnabled})!", true);
                break;
            }

            case "bypass":
            {
                foreach (Player target in ctx.Targets)
                    target.IsBypassModeEnabled = !target.IsBypassModeEnabled;

                ctx.Reply($"Toggled IsBypassModeEnabled for {ctx.Targets.Count} player(s) (first={ctx.Targets[0].IsBypassModeEnabled})!", true);
                break;
            }

            case "noclip":
            {
                foreach (Player target in ctx.Targets)
                    target.IsNoclipEnabled = !target.IsNoclipEnabled;

                ctx.Reply($"Toggled IsNoclipEnabled for {ctx.Targets.Count} player(s) (first={ctx.Targets[0].IsNoclipEnabled})!", true);
                break;
            }

            case "role":
            {
                if (!LegacyLab.API.Enums.RoleType.TryParse(arg, out LegacyLab.API.Enums.RoleType roleType))
                {
                    ctx.Reply("Usage: TESTPLAYER <PlayerId> role <RoleNameOrId>", false);
                    return;
                }

                foreach (Player target in ctx.Targets)
                    target.SetRole(roleType);

                ctx.Reply($"Set RoleType of {ctx.Targets.Count} player(s) to {roleType}!", true);
                break;
            }

            case "badge":
            {
                foreach (Player target in ctx.Targets)
                    target.BadgeText = arg;

                ctx.Reply($"Set BadgeText of {ctx.Targets.Count} player(s) to '{arg}'!", true);
                break;
            }

            case "nick":
            {
                foreach (Player target in ctx.Targets)
                    target.DisplayNickname = arg;

                ctx.Reply($"Set DisplayNickname of {ctx.Targets.Count} player(s) to '{arg}'!", true);
                break;
            }

            default:
            {
                Player p = ctx.Targets[0];
                ctx.Reply(
                    $"Player {p.Nickname} (ID={p.Id}, Display='{p.DisplayNickname}'): Role={p.RoleType} (Team={p.Team}), HP={p.Health}/{p.MaxHP}, AHP={p.ArtificialHealth:0.#}/{p.MaxArtificialHealth:0.#}, Stamina={p.Stamina:0.#}%, Alive={p.IsAlive}, Pos=({p.PositionX:0.0}, {p.PositionY:0.0}, {p.PositionZ:0.0}), Scale=({p.ScaleX:0.##}, {p.ScaleY:0.##}, {p.ScaleZ:0.##}), God={p.IsGodModeEnabled}, Bypass={p.IsBypassModeEnabled}, Noclip={p.IsNoclipEnabled}, Badge='{p.BadgeText}' ({p.BadgeColor})",
                    true);
                break;
            }
        }
    }

    /// <summary>
    /// Custom Remote Admin command demonstrating cross-version player muting/unmuting wrapper API.
    /// <para>
    /// Usage: TESTMUTE &lt;PlayerId&gt; &lt;status|mute|unmute|imute|iunmute&gt; [temp|persistent]
    /// </para>
    /// </summary>
    /// <param name="context">The command context.</param>
    [Command("TESTMUTE", CommandType.RemoteAdmin, Aliases = new[] { "tmute" }, Description = "Tests player muting/unmuting wrapper API (works on all versions including v5/v6).", Usage = "%player% status/mute/unmute/imute/iunmute [temp/persistent]")]
    private void OnTestMuteCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

        if (ctx.Targets.Count == 0)
        {
            ctx.Reply("No valid target players specified!\nUsage: TESTMUTE <PlayerId> <status|mute|unmute|imute|iunmute> [temp|persistent]", false);
            return;
        }

        string action = ctx.XValue?.ToLowerInvariant() ?? "status";
        bool isPersistent = true;
        if (ctx.Arguments.Length > 2 && (ctx.Arguments[2].Equals("temp", StringComparison.OrdinalIgnoreCase) || ctx.Arguments[2].Equals("temporary", StringComparison.OrdinalIgnoreCase)))
        {
            isPersistent = false;
        }

        var sb = new StringBuilder();
        foreach (var target in ctx.Targets)
        {
            switch (action)
            {
                case "status":
                case "info":
                    sb.AppendLine($"Player {target.Nickname} (ID: {target.Id}): IsMuted={target.IsMuted}, IsIntercomMuted={target.IsIntercomMuted}");
                    break;

                case "mute":
                    target.Mute(isIntercom: false, isPersistent: isPersistent, issuer: ctx.Sender);
                    sb.AppendLine($"Muted {target.Nickname} (ID: {target.Id}) [Voice, Persistent: {isPersistent}]. Current IsMuted: {target.IsMuted}");
                    break;

                case "unmute":
                    target.Unmute(isIntercom: false, isPersistent: isPersistent, issuer: ctx.Sender);
                    sb.AppendLine($"Unmuted {target.Nickname} (ID: {target.Id}) [Voice, Persistent: {isPersistent}]. Current IsMuted: {target.IsMuted}");
                    break;

                case "imute":
                case "intercommute":
                    target.Mute(isIntercom: true, isPersistent: isPersistent, issuer: ctx.Sender);
                    sb.AppendLine($"Muted {target.Nickname} (ID: {target.Id}) [Intercom, Persistent: {isPersistent}]. Current IsIntercomMuted: {target.IsIntercomMuted}");
                    break;

                case "iunmute":
                case "intercomunmute":
                    target.Unmute(isIntercom: true, isPersistent: isPersistent, issuer: ctx.Sender);
                    sb.AppendLine($"Unmuted {target.Nickname} (ID: {target.Id}) [Intercom, Persistent: {isPersistent}]. Current IsIntercomMuted: {target.IsIntercomMuted}");
                    break;

                default:
                    ctx.Reply($"Unknown action '{action}'!\nValid actions: status, mute, unmute, imute, iunmute", false);
                    return;
            }
        }

        ctx.Reply(sb.ToString().TrimEnd(), true);
    }

    private static bool TryParseAhp(string text, out float value)
    {
        return float.TryParse(text?.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out value);
    }
}
