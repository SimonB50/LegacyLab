using System;
using System.Collections.Generic;
using System.Text;

using MistakenLab.API.Enums;
using MistakenLab.API.Enums.Plugin;
using MistakenLab.API.Events;
using MistakenLab.API.Events.EventArgs.Player;
using MistakenLab.API.Events.Patches.RemoteAdmin;
using MistakenLab.API.Features;
using MistakenLab.API.Features.Wrappers;
using MistakenLab.API.Loader.Plugin;

using Decontamination = MistakenLab.API.Features.Wrappers.Decontamination;
using Door = MistakenLab.API.Features.Wrappers.Door;
using Elevator = MistakenLab.API.Features.Wrappers.Elevator;
using Intercom = MistakenLab.API.Features.Wrappers.Intercom;
using Map = MistakenLab.API.Features.Wrappers.Map;
using Respawn = MistakenLab.API.Features.Wrappers.Respawn;
using Room = MistakenLab.API.Features.Wrappers.Room;
using Round = MistakenLab.API.Features.Wrappers.Round;
using TeslaGate = MistakenLab.API.Features.Wrappers.TeslaGate;
using Warhead = MistakenLab.API.Features.Wrappers.Warhead;

namespace MistakenLab.ExamplePlugin;

/// <summary>
/// A minimal example plugin demonstrating how to use the plugin loader and event handlers.
/// </summary>
public class ExamplePlugin : Plugin<ExampleConfig>
{
    /// <inheritdoc />
    public override string Author => "SkibidiSigma67";

    /// <inheritdoc />
    public override string Name => "ExamplePlugin";

    /// <inheritdoc />
    public override string Description => "A simple example plugin for reference.";

    /// <inheritdoc />
    public override Version Version => new(1, 0, 0);

    /// <inheritdoc />
    public override LoadPriority Priority { get; set; } = LoadPriority.Medium;

    /// <inheritdoc />
    public override bool IsEnabled => Config.IsEnabled;

    /// <inheritdoc />
    public override void OnEnabled()
    {
        ConsoleLogger.Info($"[{Name}] {Config.GreetingMessage}");

        // Note: Event handlers are automatically registered via ExampleEvents : EventModule!
        // No manual PlayerEvents.X += ... or -= ... needed!

        // Example: Register a custom hook for a built-in Remote Admin command (GOD).
        // This allows intercepting commands (like GOD, MUTE, etc.) directly before execution,
        // and optionally overriding their description, usage, or aliases in the Remote Admin UI (v11+).
        Hooks.Register(
            "GOD",
            OnGodCommandExecuting,
            description: "Enables or disables Sigma Godmode (Hooked by ExamplePlugin).");

        // Example: Register custom Remote Admin commands that demonstrate DamageType and Player damage methods.
        // On v11+, description, usage, and aliases are also synced to the Remote Admin UI for autocomplete and HELP.
        // Usage: KILLWITH <PlayerId> [DamageType|CustomReason]
        // Usage: HURTWITH <PlayerId> <Amount> [DamageType|CustomReason]
        Hooks.Register(
            "KILLWITH",
            OnKillWithCommand,
            description: "Kills a player with a specific DamageType or custom reason.",
            usage: new[] { "%player%", "DamageType/CustomReason" },
            aliases: new[] { "kw" });

        Hooks.Register(
            "HURTWITH",
            OnHurtWithCommand,
            description: "Deals damage to a player with a specific DamageType or custom reason.",
            usage: new[] { "%player%", "Amount", "DamageType/CustomReason" },
            aliases: new[] { "hw" });

        // Example: Register custom Remote Admin command demonstrating the cross-version Inventory & Ammo API.
        // Usage: INV <PlayerId> [list|give <Item>|clear|drop|loadout]
        Hooks.Register(
            "INV",
            OnInventoryCommand,
            description: "Inspects or modifies a player's inventory and ammo (list, give, clear, drop, loadout).",
            usage: new[] { "%player%", "list/give/clear/drop/loadout", "[ItemNameOrId]" },
            aliases: new[] { "invinfo", "loadout" });

        // Example: Register custom Remote Admin command demonstrating the cross-version Pickup API.
        // Usage: PICKUP <PlayerId> [count|spawn <Item>|clear [Item]]
        Hooks.Register(
            "PICKUP",
            OnPickupCommand,
            description: "Spawns, counts, or clears item pickups on the map.",
            usage: new[] { "%player%", "count/spawn/clear", "[ItemNameOrId]" },
            aliases: new[] { "pk", "pickups" });

        // Example: Register custom Remote Admin commands demonstrating global (NOTIFY) and per-player (PBC) Broadcasts, Hints, and Console messages.
        // Usage: NOTIFY <Hint|BC|Console|Clear> <Message> <Time>
        // Usage: PBC <PlayerID> <Hint|BC|Console|Clear> <Message> <Time>
        Hooks.Register(
            "NOTIFY",
            OnNotifyCommand,
            description: "Sends a global Hint, Broadcast, or Console message to the entire server.",
            usage: new[] { "Hint/BC/Console/Clear", "Message", "Time" },
            aliases: new[] { "notifyall" });

        Hooks.Register(
            "PBC",
            OnPbcCommand,
            description: "Sends a Hint, Broadcast, or Console message to specific player(s).",
            usage: new[] { "%player%", "Hint/BC/Console/Clear", "Message", "Time" },
            aliases: new[] { "playernotify" });

        // Example: Register custom Remote Admin command to test and verify event cancellation (Shooting, Reloading, Using, Throwing, Muting, Hurting, Dying, RoleChange, Escaping).
        // Usage: EVENTBLOCK <status|shoot|reload|use|throw|mute|hurt|die|role|escape|all|clear> [on|off]
        Hooks.Register(
            "EVENTBLOCK",
            OnEventBlockCommand,
            description: "Toggles event cancellation for testing: shoot, reload, use, throw, mute, hurt, die, role, escape, all, or status.",
            usage: new[] { "status/shoot/reload/use/throw/mute/hurt/die/role/escape/all/clear", "[on/off]" },
            aliases: new[] { "eblock", "testblock" });

        // Example: Register custom Remote Admin command to test player muting/unmuting wrapper API across all versions.
        // Usage: TESTMUTE <PlayerId> <status|mute|unmute|imute|iunmute> [temp|persistent]
        Hooks.Register(
            "TESTMUTE",
            OnTestMuteCommand,
            description: "Tests player muting/unmuting wrapper API (works on all versions including v5/v6).",
            usage: new[] { "%player%", "status/mute/unmute/imute/iunmute", "[temp/persistent]" },
            aliases: new[] { "tmute" });

        // Example: Register custom Remote Admin command to test Door wrapper API across all versions.
        // Usage: TESTDOORS <open|close|lock|unlock|count>
        Hooks.Register(
            "TESTDOORS",
            OnTestDoorsCommand,
            description: "Tests Door wrapper methods across the map (open, close, lock, unlock, count).",
            usage: new[] { "open/close/lock/unlock/count" },
            aliases: new[] { "tdoors" });

        // Example: Register custom Remote Admin command to test Warhead wrapper API across all versions.
        // Usage: TESTWARHEAD <start|stop|detonate|lever|button|status>
        Hooks.Register(
            "TESTWARHEAD",
            OnTestWarheadCommand,
            description: "Tests Warhead wrapper methods (start, stop, detonate, lever, button, status).",
            usage: new[] { "start/stop/detonate/lever/button/status" },
            aliases: new[] { "twarhead" });

        // Example: Register custom Remote Admin command to test Intercom wrapper API across all versions.
        // Usage: TESTINTERCOM <reset|text <message>|status>
        Hooks.Register(
            "TESTINTERCOM",
            OnTestIntercomCommand,
            description: "Tests Intercom wrapper methods (reset, text, status).",
            usage: new[] { "reset/text/status", "[message]" },
            aliases: new[] { "ticom" });

        // Example: Register custom Remote Admin command to test Round wrapper API across all versions.
        // Usage: TESTROUND <start|end|restart|lock|unlock|llock|lunlock|status>
        Hooks.Register(
            "TESTROUND",
            OnTestRoundCommand,
            description: "Tests Round wrapper methods (start, end, restart, lock, unlock, llock, lunlock, status).",
            usage: new[] { "start/end/restart/lock/unlock/llock/lunlock/status" },
            aliases: new[] { "tround" });

        // Example: Register custom Remote Admin command to test Decontamination wrapper API across all versions.
        // Usage: TESTDECONT <force|enable|disable|status>
        Hooks.Register(
            "TESTDECONT",
            OnTestDecontCommand,
            description: "Tests LCZ Decontamination wrapper methods (force, enable, disable, status).",
            usage: new[] { "force/enable/disable/status" },
            aliases: new[] { "tdecont" });

        // Example: Register custom Remote Admin command to test Player wrapper properties & methods across all versions.
        // Usage: TESTPLAYER <PlayerId> <info|scale|hp|god|bypass|noclip|role|badge|nick> [Value]
        Hooks.Register(
            "TESTPLAYER",
            OnTestPlayerCommand,
            description: "Tests Player wrapper properties (info, scale, hp, god, bypass, noclip, role, badge, nick).",
            usage: new[] { "%player%", "info/scale/hp/god/bypass/noclip/role/badge/nick", "[Value]" },
            aliases: new[] { "tply" });

        Hooks.Register(
            "TESTCASSIE",
            OnTestCassieCommand,
            description: "Tests Cassie wrapper methods (say, glitch, clear, status).",
            usage: new[] { "say/glitch/clear/status", "[words]" },
            aliases: new[] { "tcassie" });

        Hooks.Register(
            "TESTELEVATOR",
            OnTestElevatorCommand,
            description: "Tests Elevator wrapper methods (use, lock, unlock, status).",
            usage: new[] { "use/lock/unlock/status" },
            aliases: new[] { "telv", "tlift" });

        Hooks.Register(
            "TESTTESLA",
            OnTestTeslaCommand,
            description: "Tests TeslaGate wrapper methods (trigger, burst, status).",
            usage: new[] { "trigger/burst/status" },
            aliases: new[] { "ttesla" });

        Hooks.Register(
            "TESTRESPAWN",
            OnTestRespawnCommand,
            description: "Tests Respawn wrapper methods (mtf, chaos, time, status).",
            usage: new[] { "mtf/chaos/time/status", "[seconds]" },
            aliases: new[] { "trespawn" });

        Hooks.Register(
            "TESTMAP",
            OnTestMapCommand,
            description: "Tests Map wrapper methods (seed, rooms, clearpickups, clearragdolls, status).",
            usage: new[] { "seed/rooms/clearpickups/clearragdolls/status" },
            aliases: new[] { "tmap" });

        Hooks.Register(
            "TESTROOM",
            OnTestRoomCommand,
            description: "Tests Room wrapper and RelativePosition (list, tp, info, relpos).",
            usage: new[] { "list/tp/info/relpos", "[RoomType|PlayerId]" },
            aliases: new[] { "troom" });

        Hooks.Register(
            "TESTNET",
            OnTestNetCommand,
            description: "Tests Networking, Desync & Anti-Cheat Telemetry (hide, show, fakeapp, fakenick, fakebadge, fakescale, ghostpickup, fakedoor, ac).",
            usage: new[] { "%player%", "hide/show/fakeapp/fakenick/fakebadge/fakescale/ghostpickup/fakedoor/ac", "[Args]" },
            aliases: new[] { "tnet", "desync" });

        Hooks.Register(
            "TEST914",
            OnTest914Command,
            description: "Tests SCP-914 Manager API (status, start, knob, mode, lock, unlock, open, close, upgradenow, tpintake, tpoutput, recipe).",
            usage: new[] { "status/start/knob/mode/lock/unlock/open/close/upgradenow/tpintake/tpoutput/recipe", "[Args]" },
            aliases: new[] { "t914", "scp914" });
    }

    /// <inheritdoc />
    public override void OnDisabled()
    {
        ConsoleLogger.Info($"[{Name}] Goodbye!");
    }

    public static bool BlockShooting { get; set; }

    public static bool BlockReloading { get; set; }

    public static bool BlockUsing { get; set; }

    public static bool BlockThrowing { get; set; }

    public static bool BlockMuting { get; set; }

    public static bool BlockHurting { get; set; }

    public static bool BlockDying { get; set; }

    public static bool BlockRoleChange { get; set; }

    public static bool BlockEscaping { get; set; }

    public static bool BlockElevator { get; set; }

    public static bool BlockTesla { get; set; }

    public static bool BlockRespawn { get; set; }

    public static bool BlockPickingUp { get; set; }

    public static bool BlockDropping { get; set; }

    public static bool BlockScp914 { get; set; }

    public static bool AntiCheatTelemetryEnabled { get; set; } = true;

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
    /// <param name="ctx">The Remote Admin command context.</param>
    private void OnKillWithCommand(RaContext ctx)
    {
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
    /// <param name="ctx">The Remote Admin command context.</param>
    private void OnHurtWithCommand(RaContext ctx)
    {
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

    /// <summary>
    /// Custom Remote Admin command demonstrating the universal Inventory and Ammo API across v5–v13.
    /// <para>
    /// Usage: INV &lt;PlayerId&gt; [list|give &lt;Item&gt;|clear|drop|loadout]
    /// </para>
    /// </summary>
    /// <param name="ctx">The Remote Admin command context.</param>
    private void OnInventoryCommand(RaContext ctx)
    {
        if (ctx.Targets.Count == 0)
        {
            ctx.Reply(
                "Usage: INV <PlayerId> [list|give <Item> [Ammo] [Code|S B O]|mag <Ammo>|mods <Code|S B O>|clear|drop|loadout]\nExamples:\n" +
                "  INV 1 list\n" +
                "  INV 1 give e11 40 1 2 1\n" +
                "  INV 1 mag 99\n" +
                "  INV 1 mods 1 2 1\n" +
                "  INV 1 clear\n" +
                "  INV 1 drop\n" +
                "  INV 1 loadout",
                false);
            return;
        }

        string action = string.IsNullOrEmpty(ctx.XValue) ? "list" : ctx.XValue.Trim().ToLowerInvariant();
        string arg = string.IsNullOrEmpty(ctx.Reason) ? string.Empty : ctx.Reason.Trim();

        switch (action)
        {
            case "list":
            case "info":
            {
                StringBuilder sb = new();
                foreach (Player target in ctx.Targets)
                {
                    List<Item> items = target.Items;
                    Item held = target.CurrentItem;
                    sb.AppendLine($"=== {target.Nickname} (ID: {target.Id}) [{items.Count}/8 items] ===");
                    sb.AppendLine($"Held: {(held != null ? $"{held.Type} (#{held.Serial}, dur: {held.Durability:0.#})" : "None")}");
                    sb.AppendLine($"Ammo: 9mm={target.GetAmmo(ItemType.Ammo9x19)}, 5.56mm={target.GetAmmo(ItemType.Ammo556x45)}, 7.62mm={target.GetAmmo(ItemType.Ammo762x39)}");
                    if (items.Count == 0)
                    {
                        sb.AppendLine("Items: (empty)");
                    }
                    else
                    {
                        for (int i = 0; i < items.Count; i++)
                        {
                            Item it = items[i];
                            string extra = it.IsWeapon
                                ? $"Ammo: {it.Ammo}/{it.MaxAmmo}, Mods: {it.AttachmentsCode} ({it.SightAttachment}/{it.BarrelAttachment}/{it.OtherAttachment})"
                                : $"Dur: {it.Durability:0.#}";
                            sb.AppendLine($"  [{i + 1}] {it.Type} (#{it.Serial}) - {extra}{(it.IsHeld ? " [HELD]" : string.Empty)}");
                        }
                    }
                }

                ctx.Reply(sb.ToString().TrimEnd(), true);
                break;
            }

            case "give":
            case "add":
            {
                string[] parts = string.IsNullOrEmpty(arg)
                    ? new string[0]
                    : arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                string itemToken = parts.Length > 0 ? parts[0] : string.Empty;

                if (!ItemType.TryParse(itemToken, out ItemType itemType) || itemType == ItemType.None)
                {
                    ctx.Reply($"Unknown or unsupported item '{itemToken}' on this server version. Example items: o5, medkit, e11, crossvec, mp7, logicer, usp, scp500, scp207, adrenaline, coin.", false);
                    return;
                }

                int customAmmo = parts.Length > 1 && int.TryParse(parts[1], out int parsedAmmo) ? parsedAmmo : -1;
                bool hasTripleMods = parts.Length >= 5 &&
                    int.TryParse(parts[2], out _) &&
                    int.TryParse(parts[3], out _) &&
                    int.TryParse(parts[4], out _);
                int sight = hasTripleMods ? int.Parse(parts[2]) : 0;
                int barrel = hasTripleMods ? int.Parse(parts[3]) : 0;
                int other = hasTripleMods ? int.Parse(parts[4]) : 0;
                bool hasCodeMod = !hasTripleMods && parts.Length >= 3 && uint.TryParse(parts[2], out _);
                uint modCode = hasCodeMod ? uint.Parse(parts[2]) : 0U;

                int given = 0;
                foreach (Player target in ctx.Targets)
                {
                    if (itemType.IsAmmo)
                    {
                        target.AddAmmo(itemType, customAmmo > 0 ? customAmmo : 60);
                        given++;
                    }
                    else
                    {
                        Item added;
                        if (hasTripleMods)
                            added = target.AddItem(itemType, customAmmo, sight, barrel, other);
                        else if (hasCodeMod)
                            added = target.AddItem(itemType, customAmmo, modCode);
                        else if (customAmmo >= 0)
                            added = target.AddItem(itemType, customAmmo);
                        else
                            added = target.AddItem(itemType);

                        if (added != null)
                        {
                            if (target.CurrentItemType == ItemType.None)
                                added.Equip();
                            given++;
                        }
                    }
                }

                ctx.Reply($"Gave {itemType} to {given}/{ctx.Targets.Count} player(s).", given > 0);
                break;
            }

            case "mag":
            case "ammo":
            {
                if (!int.TryParse(arg, out int magAmmo) || magAmmo < 0)
                {
                    ctx.Reply("Usage: INV <PlayerId> mag <Ammo>", false);
                    return;
                }

                int updated = 0;
                foreach (Player target in ctx.Targets)
                {
                    Item held = target.CurrentItem;
                    if (held != null)
                    {
                        held.Ammo = magAmmo;
                        updated++;
                    }
                }

                ctx.Reply($"Updated held item magazine ammo to {magAmmo} for {updated}/{ctx.Targets.Count} player(s).", updated > 0);
                break;
            }

            case "mods":
            case "attachments":
            {
                string[] parts = string.IsNullOrEmpty(arg)
                    ? new string[0]
                    : arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                bool isTriple = parts.Length >= 3 &&
                    int.TryParse(parts[0], out _) &&
                    int.TryParse(parts[1], out _) &&
                    int.TryParse(parts[2], out _);
                bool isCode = !isTriple && parts.Length == 1 && uint.TryParse(parts[0], out _);

                if (!isTriple && !isCode)
                {
                    ctx.Reply("Usage: INV <PlayerId> mods <Code | Sight Barrel Other>\nExamples:\n  INV 1 mods 1 2 1\n  INV 1 mods 68", false);
                    return;
                }

                int updated = 0;
                foreach (Player target in ctx.Targets)
                {
                    Item held = target.CurrentItem;
                    if (held == null || !held.IsWeapon)
                        continue;

                    if (isTriple)
                        held.SetAttachments(int.Parse(parts[0]), int.Parse(parts[1]), int.Parse(parts[2]));
                    else
                        held.SetAttachments(uint.Parse(parts[0]));

                    updated++;
                }

                ctx.Reply($"Updated attachments on held weapon for {updated}/{ctx.Targets.Count} player(s).", updated > 0);
                break;
            }

            case "clear":
            {
                foreach (Player target in ctx.Targets)
                    target.ClearInventory(clearAmmo: true);

                ctx.Reply($"Cleared inventory and ammo for {ctx.Targets.Count} player(s).", true);
                break;
            }

            case "drop":
            {
                foreach (Player target in ctx.Targets)
                    target.DropAllItems();

                ctx.Reply($"Dropped all items and ammo for {ctx.Targets.Count} player(s).", true);
                break;
            }

            case "loadout":
            {
                ItemType[] preset =
                {
                    ItemType.KeycardO5,
                    ItemType.GunE11SR,
                    ItemType.GunCOM18,
                    ItemType.Medkit,
                    ItemType.Adrenaline,
                    ItemType.SCP500,
                    ItemType.GrenadeFrag,
                };

                foreach (Player target in ctx.Targets)
                {
                    target.ResetInventory(preset, clearAmmo: true);
                    target.SetAmmo(ItemType.Ammo556x45, 120);
                    target.SetAmmo(ItemType.Ammo9x19, 60);
                    target.CurrentItemType = ItemType.GunE11SR;
                }

                ctx.Reply($"Applied combat loadout to {ctx.Targets.Count} player(s)!", true);
                break;
            }

            default:
                ctx.Reply($"Unknown subcommand '{action}'. Use: list, give <Item>, mag <Ammo>, mods <Code|S B O>, clear, drop, or loadout.", false);
                break;
        }
    }

    /// <summary>
    /// Custom Remote Admin command demonstrating the universal <see cref="MistakenLab.API.Features.Wrappers.Pickup"/> API across v5–v13.
    /// <para>
    /// Usage: PICKUP &lt;PlayerId&gt; [count|spawn &lt;Item&gt;|clear [Item]]
    /// </para>
    /// </summary>
    /// <param name="ctx">The Remote Admin command context.</param>
    private void OnPickupCommand(RaContext ctx)
    {
        const string pickupUsage =
            "Usage: PICKUP <PlayerId> [count|spawn <Item> [Scale|X Y Z]|scale <Scale|X Y Z>|clear [Item]]\nExamples:\n" +
            "  PICKUP count\n" +
            "  PICKUP 1 spawn o5\n" +
            "  PICKUP 1 spawn o5 3\n" +
            "  PICKUP 1 spawn o5 2 0.5 2\n" +
            "  PICKUP scale 2.5\n" +
            "  PICKUP clear o5\n" +
            "  PICKUP clear";

        if (string.IsNullOrEmpty(ctx.XValue))
        {
            ctx.Reply(pickupUsage, false);
            return;
        }

        string action = ctx.XValue.Trim().ToLowerInvariant();
        string arg = string.IsNullOrEmpty(ctx.Reason) ? string.Empty : ctx.Reason.Trim();

        switch (action)
        {
            case "count":
            case "list":
            {
                List<MistakenLab.API.Features.Wrappers.Pickup> all = MistakenLab.API.Features.Wrappers.Pickup.List;
                ctx.Reply($"There are currently {all.Count} pickup(s) on the map.", true);
                break;
            }

            case "spawn":
            {
                if (ctx.Targets.Count == 0 || string.IsNullOrEmpty(arg))
                {
                    ctx.Reply("Usage: PICKUP <PlayerId> spawn <ItemNameOrId> [Scale | ScaleX ScaleY ScaleZ]\nExample: PICKUP 1 spawn o5 3", false);
                    return;
                }

                string[] parts = arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                string itemInput = parts[0];

                if (!MistakenLab.API.Enums.ItemType.TryParse(itemInput, out MistakenLab.API.Enums.ItemType itemType) || itemType == MistakenLab.API.Enums.ItemType.None)
                {
                    ctx.Reply($"Unknown or unsupported item '{itemInput}' on this server version.", false);
                    return;
                }

                bool hasCustomScale = TryParseScale(parts, 1, out float sx, out float sy, out float sz);

                int spawnedCount = 0;
                foreach (Player target in ctx.Targets)
                {
                    MistakenLab.API.Features.Wrappers.Pickup spawned = hasCustomScale
                        ? target.SpawnPickup(itemType, sx, sy, sz)
                        : target.SpawnPickup(itemType);
                    if (spawned != null)
                        spawnedCount++;
                }

                string scaleInfo = hasCustomScale ? $" (scale: {sx}x{sy}x{sz})" : string.Empty;
                ctx.Reply($"Spawned {spawnedCount} '{itemType}' pickup(s){scaleInfo} at target player position(s)!", spawnedCount > 0);
                break;
            }

            case "scale":
            case "size":
            {
                if (string.IsNullOrEmpty(arg))
                {
                    ctx.Reply("Usage: PICKUP scale <UniformScale | ScaleX ScaleY ScaleZ>\nExample: PICKUP scale 2.5", false);
                    return;
                }

                string[] parts = arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (!TryParseScale(parts, 0, out float sx, out float sy, out float sz))
                {
                    ctx.Reply("Invalid scale format. Usage: PICKUP scale <UniformScale | ScaleX ScaleY ScaleZ>", false);
                    return;
                }

                List<MistakenLab.API.Features.Wrappers.Pickup> all = MistakenLab.API.Features.Wrappers.Pickup.List;
                for (int i = 0; i < all.Count; i++)
                {
                    all[i].SetScale(sx, sy, sz);
                }

                ctx.Reply($"Scaled {all.Count} pickup(s) on the map to ({sx}, {sy}, {sz})!", true);
                break;
            }

            case "clear":
            {
                if (!string.IsNullOrEmpty(arg))
                {
                    if (!MistakenLab.API.Enums.ItemType.TryParse(arg, out MistakenLab.API.Enums.ItemType filterType) || filterType == MistakenLab.API.Enums.ItemType.None)
                    {
                        ctx.Reply($"Unknown item '{arg}' to clear.", false);
                        return;
                    }

                    int clearedFiltered = MistakenLab.API.Features.Wrappers.Pickup.ClearAll(filterType);
                    ctx.Reply($"Cleared {clearedFiltered} '{filterType}' pickup(s) from the map.", true);
                }
                else
                {
                    int clearedAll = MistakenLab.API.Features.Wrappers.Pickup.ClearAll();
                    ctx.Reply($"Cleared all {clearedAll} pickup(s) from the map.", true);
                }

                break;
            }

            default:
                ctx.Reply(pickupUsage, false);
                break;
        }
    }

    /// <summary>
    /// Custom Remote Admin command demonstrating global <see cref="Server.Broadcast"/>, <see cref="Server.ShowHint"/>,
    /// <see cref="Server.SendConsoleMessage"/>, and <see cref="Server.ClearBroadcasts"/> across v5–v13.
    /// <para>
    /// Usage: NOTIFY &lt;Hint|BC|Console|Clear&gt; &lt;Message&gt; &lt;Time&gt;
    /// </para>
    /// </summary>
    /// <param name="ctx">The Remote Admin command context.</param>
    private void OnNotifyCommand(RaContext ctx)
    {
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
    /// <param name="ctx">The Remote Admin command context.</param>
    private void OnPbcCommand(RaContext ctx)
    {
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

    private static bool TryParseMessageAndTime(string[] args, int startIndex, out string message, out float duration)
    {
        message = string.Empty;
        duration = 0f;

        if (args == null || args.Length - startIndex < 2)
            return false;

        string timeToken = args[args.Length - 1];
        if (!float.TryParse(timeToken, out duration) || duration <= 0f)
            return false;

        int msgCount = args.Length - startIndex - 1;
        string[] msgParts = new string[msgCount];
        Array.Copy(args, startIndex, msgParts, 0, msgCount);
        message = string.Join(" ", msgParts).Trim();
        return !string.IsNullOrEmpty(message);
    }

    private static bool TryParseMessageAndTime(string rawReason, out string message, out float duration)
    {
        message = string.Empty;
        duration = 0f;

        if (string.IsNullOrEmpty(rawReason))
            return false;

        string[] parts = rawReason.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        return TryParseMessageAndTime(parts, 0, out message, out duration);
    }

    private static bool TryParseScale(string[] parts, int startIndex, out float sx, out float sy, out float sz)
    {
        sx = 1f;
        sy = 1f;
        sz = 1f;

        if (parts == null || parts.Length <= startIndex)
            return false;

        int remaining = parts.Length - startIndex;
        if (remaining == 1 &&
            float.TryParse(parts[startIndex], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float uniform))
        {
            sx = uniform;
            sy = uniform;
            sz = uniform;
            return true;
        }

        if (remaining >= 3 &&
            float.TryParse(parts[startIndex], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float parsedX) &&
            float.TryParse(parts[startIndex + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float parsedY) &&
            float.TryParse(parts[startIndex + 2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float parsedZ))
        {
            sx = parsedX;
            sy = parsedY;
            sz = parsedZ;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Parses a string into a <see cref="DamageType"/>.
    /// Returns null if the string represents a custom death reason rather than a standard damage type.
    /// </summary>
    /// <param name="typeName">The name of the damage type.</param>
    /// <returns>The matched <see cref="DamageType"/>, or null if custom reason.</returns>
    private static DamageType ParseDamageType(string typeName)
    {
        if (string.IsNullOrEmpty(typeName))
        {
            return DamageType.None;
        }

        switch (typeName.Trim().ToLowerInvariant())
        {
            case "falldown":
            case "fall":
                return DamageType.Falldown;
            case "tesla":
                return DamageType.Tesla;
            case "nuke":
            case "warhead":
                return DamageType.Nuke;
            case "decont":
            case "decontamination":
                return DamageType.Decontamination;
            case "wall":
            case "crushed":
                return DamageType.Wall;
            case "pocket":
            case "pocketdecay":
                return DamageType.Pocket;
            case "bleeding":
            case "bleed":
                return DamageType.Bleeding;
            case "poison":
            case "poisoned":
                return DamageType.Poison;
            case "asphyxiation":
                return DamageType.Asphyxiation;
            case "scp207":
            case "cola":
                return DamageType.Scp207;
            case "severedhands":
            case "hands":
                return DamageType.SeveredHands;
            case "hypothermia":
                return DamageType.Hypothermia;
            case "microhid":
            case "hid":
                return DamageType.MicroHid;
            case "grenade":
            case "explosion":
                return DamageType.Grenade;
            case "scp049":
                return DamageType.Scp049;
            case "scp0492":
            case "zombie":
                return DamageType.Scp0492;
            case "scp096":
                return DamageType.Scp096;
            case "scp173":
                return DamageType.Scp173;
            case "scp939":
                return DamageType.Scp939;
            case "recontainment":
            case "contain":
                return DamageType.Recontainment;
            case "lure":
                return DamageType.Lure;
            case "com15":
                return DamageType.Com15;
            case "e11":
            case "e11standardrifle":
                return DamageType.E11StandardRifle;
            case "logicer":
                return DamageType.Logicer;
            case "usp":
            case "revolver":
                return DamageType.Usp;
            case "p90":
            case "crossvec":
                return DamageType.P90;
            case "shotgun":
                return DamageType.Shotgun;
            case "disruptor":
                return DamageType.Disruptor;
            case "none":
                return DamageType.None;
            default:
                return null;
        }
    }

    /// <summary>
    /// Custom Remote Admin command to test and verify event cancellation (Shooting, Reloading, Using, Throwing).
    /// <para>
    /// Usage: EVENTBLOCK &lt;status|shoot|reload|use|throw|all|clear&gt; [on|off]
    /// </para>
    /// </summary>
    /// <param name="ctx">The Remote Admin command context.</param>
    private void OnEventBlockCommand(RaContext ctx)
    {
        string subCommand = ctx.Arguments != null && ctx.Arguments.Length > 1
            ? ctx.Arguments[1].Trim().ToLowerInvariant()
            : "status";

        string toggle = ctx.Arguments != null && ctx.Arguments.Length > 2
            ? ctx.Arguments[2].Trim().ToLowerInvariant()
            : null;

        switch (subCommand)
        {
            case "shoot":
            case "shooting":
                BlockShooting = ParseToggle(toggle, BlockShooting);
                ctx.Reply($"[EVENTBLOCK] Block Shooting: {(BlockShooting ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "reload":
            case "reloading":
                BlockReloading = ParseToggle(toggle, BlockReloading);
                ctx.Reply($"[EVENTBLOCK] Block Reloading: {(BlockReloading ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "use":
            case "using":
                BlockUsing = ParseToggle(toggle, BlockUsing);
                ctx.Reply($"[EVENTBLOCK] Block Using: {(BlockUsing ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "throw":
            case "throwing":
                BlockThrowing = ParseToggle(toggle, BlockThrowing);
                ctx.Reply($"[EVENTBLOCK] Block Throwing: {(BlockThrowing ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "mute":
            case "muting":
                BlockMuting = ParseToggle(toggle, BlockMuting);
                ctx.Reply($"[EVENTBLOCK] Block Muting: {(BlockMuting ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "hurt":
            case "hurting":
            case "damage":
                BlockHurting = ParseToggle(toggle, BlockHurting);
                ctx.Reply($"[EVENTBLOCK] Block Hurting: {(BlockHurting ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "die":
            case "dying":
            case "death":
                BlockDying = ParseToggle(toggle, BlockDying);
                ctx.Reply($"[EVENTBLOCK] Block Dying: {(BlockDying ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "role":
            case "changingrole":
                BlockRoleChange = ParseToggle(toggle, BlockRoleChange);
                ctx.Reply($"[EVENTBLOCK] Block Role Change: {(BlockRoleChange ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "escape":
            case "escaping":
                BlockEscaping = ParseToggle(toggle, BlockEscaping);
                ctx.Reply($"[EVENTBLOCK] Block Escaping: {(BlockEscaping ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "elevator":
            case "lift":
                BlockElevator = ParseToggle(toggle, BlockElevator);
                ctx.Reply($"[EVENTBLOCK] Block Elevator: {(BlockElevator ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "tesla":
                BlockTesla = ParseToggle(toggle, BlockTesla);
                ctx.Reply($"[EVENTBLOCK] Block Tesla: {(BlockTesla ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "respawn":
                BlockRespawn = ParseToggle(toggle, BlockRespawn);
                ctx.Reply($"[EVENTBLOCK] Block Respawn: {(BlockRespawn ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "pickup":
            case "pickingup":
                BlockPickingUp = ParseToggle(toggle, BlockPickingUp);
                ctx.Reply($"[EVENTBLOCK] Block Picking Up Items: {(BlockPickingUp ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "drop":
            case "dropping":
                BlockDropping = ParseToggle(toggle, BlockDropping);
                ctx.Reply($"[EVENTBLOCK] Block Dropping Items: {(BlockDropping ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "914":
            case "scp914":
                BlockScp914 = ParseToggle(toggle, BlockScp914);
                ctx.Reply($"[EVENTBLOCK] Block SCP-914: {(BlockScp914 ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "all":
                bool allState = ParseToggle(toggle, BlockShooting || BlockReloading || BlockUsing || BlockThrowing || BlockMuting || BlockHurting || BlockDying || BlockRoleChange || BlockEscaping || BlockElevator || BlockTesla || BlockRespawn || BlockPickingUp || BlockDropping || BlockScp914);
                BlockShooting = allState;
                BlockReloading = allState;
                BlockUsing = allState;
                BlockThrowing = allState;
                BlockMuting = allState;
                BlockHurting = allState;
                BlockDying = allState;
                BlockRoleChange = allState;
                BlockEscaping = allState;
                BlockElevator = allState;
                BlockTesla = allState;
                BlockRespawn = allState;
                BlockPickingUp = allState;
                BlockDropping = allState;
                BlockScp914 = allState;
                ctx.Reply($"[EVENTBLOCK] Block ALL actions: {(allState ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "clear":
            case "reset":
                BlockShooting = false;
                BlockReloading = false;
                BlockUsing = false;
                BlockThrowing = false;
                BlockMuting = false;
                BlockHurting = false;
                BlockDying = false;
                BlockRoleChange = false;
                BlockEscaping = false;
                BlockElevator = false;
                BlockTesla = false;
                BlockRespawn = false;
                BlockPickingUp = false;
                BlockDropping = false;
                BlockScp914 = false;
                ctx.Reply("[EVENTBLOCK] All blocks CLEARED (all actions allowed).", true);
                break;

            default:
                ctx.Reply(
                    $"[EVENTBLOCK Status]\n" +
                    $"  Shooting: {(BlockShooting ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Reloading: {(BlockReloading ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Using Items: {(BlockUsing ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Throwing Items: {(BlockThrowing ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Picking Up Items: {(BlockPickingUp ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Dropping Items: {(BlockDropping ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Muting: {(BlockMuting ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Hurting: {(BlockHurting ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Dying: {(BlockDying ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Role Change: {(BlockRoleChange ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Escaping: {(BlockEscaping ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Elevator: {(BlockElevator ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Tesla: {(BlockTesla ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Respawn: {(BlockRespawn ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-914: {(BlockScp914 ? "BLOCKED" : "ALLOWED")}\n\n" +
                    $"Usage: EVENTBLOCK <status|shoot|reload|use|throw|pickup|drop|mute|hurt|die|role|escape|elevator|tesla|respawn|914|all|clear> [on|off]",
                    true);
                break;
        }
    }

    private static bool ParseToggle(string toggle, bool current)
    {
        if (toggle == "on" || toggle == "true" || toggle == "1")
            return true;
        if (toggle == "off" || toggle == "false" || toggle == "0")
            return false;
        return !current;
    }

    /// <summary>
    /// Custom Remote Admin command demonstrating cross-version player muting/unmuting wrapper API.
    /// <para>
    /// Usage: TESTMUTE &lt;PlayerId&gt; &lt;status|mute|unmute|imute|iunmute&gt; [temp|persistent]
    /// </para>
    /// </summary>
    /// <param name="ctx">The Remote Admin context.</param>
    private void OnTestMuteCommand(RaContext ctx)
    {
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

    private void OnTestDoorsCommand(RaContext ctx)
    {
        string action = !string.IsNullOrEmpty(ctx.XValue) ? ctx.XValue.ToLower() : "count";
        List<Door> doors = Door.List;

        switch (action)
        {
            case "open":
                int opened = 0;
                foreach (Door d in doors)
                {
                    d.Open();
                    opened++;
                }

                ctx.Reply($"Opened {opened} doors on the map.", true);
                break;

            case "close":
                int closed = 0;
                foreach (Door d in doors)
                {
                    d.Close();
                    closed++;
                }

                ctx.Reply($"Closed {closed} doors on the map.", true);
                break;

            case "lock":
                int locked = 0;
                foreach (Door d in doors)
                {
                    d.Lock();
                    locked++;
                }

                ctx.Reply($"Locked {locked} doors on the map.", true);
                break;

            case "unlock":
                int unlocked = 0;
                foreach (Door d in doors)
                {
                    d.Unlock();
                    unlocked++;
                }

                ctx.Reply($"Unlocked {unlocked} doors on the map.", true);
                break;

            default:
                ctx.Reply($"Found {doors.Count} doors on the map.", true);
                break;
        }
    }

    private void OnTestWarheadCommand(RaContext ctx)
    {
        string action = string.IsNullOrEmpty(ctx.XValue) ? "status" : ctx.XValue.Trim().ToLowerInvariant();
        switch (action)
        {
            case "start":
                Warhead.Start();
                ctx.Reply("Warhead countdown started via Warhead.Start()!", true);
                break;

            case "stop":
            case "cancel":
                Warhead.Stop();
                ctx.Reply("Warhead countdown stopped via Warhead.Stop()!", true);
                break;

            case "detonate":
                Warhead.Detonate();
                ctx.Reply("Warhead detonated via Warhead.Detonate()!", true);
                break;

            case "lever":
                Warhead.IsLeverArm = !Warhead.IsLeverArm;
                ctx.Reply($"Warhead lever toggled via Warhead.IsLeverArm: {Warhead.IsLeverArm}!", true);
                break;

            case "button":
                Warhead.IsKeycardEntered = !Warhead.IsKeycardEntered;
                ctx.Reply($"Warhead keycard button toggled via Warhead.IsKeycardEntered: {Warhead.IsKeycardEntered}!", true);
                break;

            default:
                ctx.Reply($"Warhead Status: InProgress={Warhead.IsInProgress}, Detonated={Warhead.IsDetonated}, Timer={Warhead.DetonationTimer:0.#}s, Locked={Warhead.IsLocked}, LeverArm={Warhead.IsLeverArm}, KeycardEntered={Warhead.IsKeycardEntered}", true);
                break;
        }
    }

    private void OnTestIntercomCommand(RaContext ctx)
    {
        string action = string.IsNullOrEmpty(ctx.XValue) ? "status" : ctx.XValue.Trim().ToLowerInvariant();
        switch (action)
        {
            case "reset":
                Intercom.Reset();
                ctx.Reply("Intercom reset via Intercom.Reset()!", true);
                break;

            case "text":
                string newText = string.IsNullOrEmpty(ctx.Reason) ? "MistakenLab Intercom" : ctx.Reason.Trim();
                Intercom.CustomText = newText;
                ctx.Reply($"Intercom text set to: '{newText}' via Intercom.CustomText!", true);
                break;

            default:
                string speakerInfo = Intercom.Speaker != null ? $"{Intercom.Speaker.Nickname} (ID: {Intercom.Speaker.Id})" : "None";
                ctx.Reply($"Intercom Status: Speaker={speakerInfo}, IsSpeaking={Intercom.IsSpeaking}, RemainingCooldown={Intercom.RemainingCooldown:0.#}s, SpeechRemainingTime={Intercom.SpeechRemainingTime:0.#}s, CustomText='{Intercom.CustomText}'", true);
                break;
        }
    }

    private void OnTestRoundCommand(RaContext ctx)
    {
        string action = string.IsNullOrEmpty(ctx.XValue) ? "status" : ctx.XValue.Trim().ToLowerInvariant();
        switch (action)
        {
            case "start":
                Round.Start();
                ctx.Reply("Round forced to start via Round.Start()!", true);
                break;

            case "end":
                Round.End();
                ctx.Reply("Round forced to end via Round.End()!", true);
                break;

            case "restart":
                Round.Restart();
                ctx.Reply("Round restart initiated via Round.Restart()!", true);
                break;

            case "lock":
                Round.RoundLock = true;
                ctx.Reply("RoundLock enabled via Round.RoundLock = true!", true);
                break;

            case "unlock":
                Round.RoundLock = false;
                ctx.Reply("RoundLock disabled via Round.RoundLock = false!", true);
                break;

            case "llock":
                Round.LobbyLock = true;
                ctx.Reply("LobbyLock enabled via Round.LobbyLock = true!", true);
                break;

            case "lunlock":
                Round.LobbyLock = false;
                ctx.Reply("LobbyLock disabled via Round.LobbyLock = false!", true);
                break;

            default:
                ctx.Reply($"Round Status: IsStarted={Round.IsStarted}, IsEnded={Round.IsEnded}, IsLobby={Round.IsLobby}, Duration={Round.Duration.Minutes:D2}:{Round.Duration.Seconds:D2}, RoundNumber={Round.RoundNumber}, LobbyTime={Round.LobbyTimeRemaining}s, RoundLock={Round.RoundLock}, LobbyLock={Round.LobbyLock}, Kills={Round.Kills}, EscapedD={Round.EscapedClassD}, EscapedSci={Round.EscapedScientists}, SurvivingSCPs={Round.SurvivingSCPs}, Zombies={Round.Zombies}", true);
                break;
        }
    }

    private void OnTestDecontCommand(RaContext ctx)
    {
        string action = string.IsNullOrEmpty(ctx.XValue) ? "status" : ctx.XValue.Trim().ToLowerInvariant();
        switch (action)
        {
            case "force":
            case "start":
                Decontamination.ForceDecontamination();
                ctx.Reply("LCZ Decontamination forced via Decontamination.ForceDecontamination()!", true);
                break;

            case "enable":
                Decontamination.Enable();
                ctx.Reply("LCZ Decontamination enabled via Decontamination.Enable()!", true);
                break;

            case "disable":
                Decontamination.Disable();
                ctx.Reply("LCZ Decontamination disabled via Decontamination.Disable()!", true);
                break;

            default:
                ctx.Reply($"Decontamination Status: IsDecontaminating={Decontamination.IsDecontaminating}, IsEnabled={Decontamination.IsEnabled}, ElapsedTime={Decontamination.ElapsedTime:0.#}s, CurrentPhase={Decontamination.CurrentPhase}", true);
                break;
        }
    }

    private void OnTestPlayerCommand(RaContext ctx)
    {
        if (ctx.Targets.Count == 0)
        {
            ctx.Reply("Usage: TESTPLAYER <PlayerId> <info|scale|hp|god|bypass|noclip|role|badge|nick> [Value]", false);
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
                if (!MistakenLab.API.Enums.RoleType.TryParse(arg, out MistakenLab.API.Enums.RoleType roleType))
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
                    $"Player {p.Nickname} (ID={p.Id}, Display='{p.DisplayNickname}'): Role={p.RoleType} (Team={p.Team}), HP={p.Health}/{p.MaxHP}, Alive={p.IsAlive}, Pos=({p.PositionX:0.0}, {p.PositionY:0.0}, {p.PositionZ:0.0}), Scale=({p.ScaleX:0.##}, {p.ScaleY:0.##}, {p.ScaleZ:0.##}), God={p.IsGodModeEnabled}, Bypass={p.IsBypassModeEnabled}, Noclip={p.IsNoclipEnabled}, Badge='{p.BadgeText}' ({p.BadgeColor})",
                    true);
                break;
            }
        }
    }

    private void OnTestCassieCommand(RaContext ctx)
    {
        string action = ctx.Arguments != null && ctx.Arguments.Length > 1
            ? ctx.Arguments[1].Trim().ToLowerInvariant()
            : "status";
        string words = ctx.Arguments != null && ctx.Arguments.Length > 2
            ? string.Join(" ", ctx.Arguments, 2, ctx.Arguments.Length - 2).Trim()
            : "M T F UNIT EPSILON 11 DESIGNATED ALPHA 1 HAS ENTERED THE FACILITY";

        switch (action)
        {
            case "say":
            case "msg":
                Cassie.Message(words, makeHold: false, makeNoise: true, isSubtitles: true);
                ctx.Reply($"Sent CASSIE message (est. {Cassie.CalculateDuration(words):0.#}s): \"{words}\"", true);
                break;

            case "glitch":
                Cassie.GlitchyMessage(words, 0.25f, 0.15f);
                ctx.Reply($"Sent glitchy CASSIE message: \"{words}\"", true);
                break;

            case "clear":
                Cassie.Clear();
                ctx.Reply("Cleared CASSIE queue!", true);
                break;

            default:
                ctx.Reply($"CASSIE Status: IsSpeaking={Cassie.IsSpeaking}", true);
                break;
        }
    }

    private void OnTestElevatorCommand(RaContext ctx)
    {
        string action = !string.IsNullOrEmpty(ctx.XValue) ? ctx.XValue.Trim().ToLowerInvariant() : "status";
        List<Elevator> elevators = Elevator.List;

        switch (action)
        {
            case "use":
                int used = 0;
                foreach (Elevator el in elevators)
                {
                    if (el.Use())
                        used++;
                }

                ctx.Reply($"Triggered {used}/{elevators.Count} elevator(s).", true);
                break;

            case "lock":
                foreach (Elevator el in elevators)
                    el.Lock();
                ctx.Reply($"Locked {elevators.Count} elevator(s).", true);
                break;

            case "unlock":
                foreach (Elevator el in elevators)
                    el.Unlock();
                ctx.Reply($"Unlocked {elevators.Count} elevator(s).", true);
                break;

            default:
                StringBuilder sb = new();
                sb.AppendLine($"Found {elevators.Count} elevator(s):");
                foreach (Elevator el in elevators)
                    sb.AppendLine($"  - {el.Name}: Status={el.Status}, Locked={el.IsLocked}, Operative={el.IsOperative}");
                ctx.Reply(sb.ToString().TrimEnd(), true);
                break;
        }
    }

    private void OnTestTeslaCommand(RaContext ctx)
    {
        string action = !string.IsNullOrEmpty(ctx.XValue) ? ctx.XValue.Trim().ToLowerInvariant() : "status";
        List<TeslaGate> gates = TeslaGate.List;

        switch (action)
        {
            case "trigger":
                foreach (TeslaGate gate in gates)
                    gate.Trigger(isInstant: false);
                ctx.Reply($"Triggered {gates.Count} TeslaGate(s).", true);
                break;

            case "burst":
            case "instant":
                foreach (TeslaGate gate in gates)
                    gate.Trigger(isInstant: true);
                ctx.Reply($"Instant-bursted {gates.Count} TeslaGate(s).", true);
                break;

            default:
                ctx.Reply($"Found {gates.Count} TeslaGate(s) on the map.", true);
                break;
        }
    }

    private void OnTestRespawnCommand(RaContext ctx)
    {
        string action = !string.IsNullOrEmpty(ctx.XValue) ? ctx.XValue.Trim().ToLowerInvariant() : "status";
        switch (action)
        {
            case "mtf":
            case "ntf":
                Respawn.SpawnMtf();
                ctx.Reply("Forced MTF respawn wave via Respawn.SpawnMtf()!", true);
                break;

            case "chaos":
            case "ci":
                Respawn.SpawnChaos();
                ctx.Reply("Forced Chaos Insurgency respawn wave via Respawn.SpawnChaos()!", true);
                break;

            case "time":
                if (float.TryParse(ctx.Reason, out float seconds))
                {
                    Respawn.TimeUntilRespawn = seconds;
                    ctx.Reply($"Set Respawn.TimeUntilRespawn to {seconds:0.#}s!", true);
                }
                else
                {
                    ctx.Reply("Usage: TESTRESPAWN time <seconds>", false);
                }

                break;

            default:
                ctx.Reply($"Respawn Status: NextKnownTeam={Respawn.NextKnownTeam}, TimeUntilRespawn={Respawn.TimeUntilRespawn:0.#}s, IsSpawning={Respawn.IsSpawning}", true);
                break;
        }
    }

    private void OnTestMapCommand(RaContext ctx)
    {
        string action = !string.IsNullOrEmpty(ctx.XValue) ? ctx.XValue.Trim().ToLowerInvariant() : "status";
        switch (action)
        {
            case "seed":
                ctx.Reply($"Map.Seed: {Map.Seed}", true);
                break;

            case "rooms":
                ctx.Reply($"Map has {Map.Rooms.Count} room(s) generated.", true);
                break;

            case "clearpickups":
            case "cpk":
                int removedPickups = Map.ClearPickups();
                ctx.Reply($"Cleared {removedPickups} pickup(s) via Map.ClearPickups().", true);
                break;

            case "clearragdolls":
            case "crag":
                int removedRagdolls = Map.ClearRagdolls();
                ctx.Reply($"Cleared {removedRagdolls} ragdoll(s) via Map.ClearRagdolls().", true);
                break;

            default:
                ctx.Reply($"Map Status: Seed={Map.Seed}, Rooms={Map.Rooms.Count}, Pickups={Pickup.List.Count}", true);
                break;
        }
    }

    private void OnTestRoomCommand(RaContext ctx)
    {
        string action = !string.IsNullOrEmpty(ctx.XValue) ? ctx.XValue.Trim().ToLowerInvariant() : "info";
        switch (action)
        {
            case "list":
                StringBuilder sb = new();
                sb.AppendLine($"Total Rooms: {Room.List.Count}");
                int shown = 0;
                foreach (Room r in Room.List)
                {
                    if (shown++ >= 15)
                    {
                        sb.AppendLine($"... and {Room.List.Count - 15} more.");
                        break;
                    }

                    sb.AppendLine($"- {r.Type.Name} [{r.Zone}] @ ({r.PositionX:0.#}, {r.PositionY:0.#}, {r.PositionZ:0.#})");
                }

                ctx.Reply(sb.ToString().TrimEnd(), true);
                break;

            case "tp":
                if (string.IsNullOrEmpty(ctx.Reason))
                {
                    ctx.Reply("Usage: TESTROOM tp <RoomType>", false);
                    return;
                }

                if (!RoomType.TryParse(ctx.Reason.Trim(), out RoomType targetType))
                {
                    ctx.Reply($"Unknown room type: '{ctx.Reason}'", false);
                    return;
                }

                Room targetRoom = Room.Get(targetType);
                if (targetRoom == null)
                {
                    ctx.Reply($"Room '{targetType.Name}' not found on the current map layout.", false);
                    return;
                }

                Player tpTarget = ctx.Targets.Count > 0 ? ctx.Targets[0] : ctx.Sender;
                if (tpTarget == null)
                {
                    ctx.Reply("No valid player found to teleport.", false);
                    return;
                }

                tpTarget.TeleportTo(targetRoom);
                ctx.Reply($"Teleported {tpTarget.Nickname} to {targetRoom.Type.Name} ({targetRoom.PositionX:0.#}, {targetRoom.PositionY:0.#}, {targetRoom.PositionZ:0.#}).", true);
                break;

            case "relpos":
                Player relPlayer = ctx.Targets.Count > 0 ? ctx.Targets[0] : ctx.Sender;
                if (relPlayer == null)
                {
                    ctx.Reply("No valid player to test relative position on.", false);
                    return;
                }

                Room curRoom = relPlayer.Room;
                if (curRoom == null)
                {
                    ctx.Reply($"Player {relPlayer.Nickname} is not inside a recognized room.", false);
                    return;
                }

                RelativePosition relPos = new(curRoom, 0f, 2f, 0f);
                relPlayer.TeleportTo(relPos);
                ctx.Reply($"Relative teleported {relPlayer.Nickname} via {relPos}!", true);
                break;

            case "info":
            default:
                Player target = ctx.Targets.Count > 0 ? ctx.Targets[0] : ctx.Sender;
                if (target == null)
                {
                    ctx.Reply("Usage: TESTROOM [list|tp <RoomType>|info [%player%]|relpos [%player%]]", false);
                    return;
                }

                Room room = target.Room;
                ZoneType zone = target.Zone;
                string roomName = room != null ? room.Type.Name : "None";
                ctx.Reply($"Player {target.Nickname}: Room={roomName}, Zone={zone}, Pos=({target.PositionX:0.#}, {target.PositionY:0.#}, {target.PositionZ:0.#})", true);
                break;
        }
    }

    private void OnTestNetCommand(RaContext ctx)
    {
        const string usage =
            "Usage: TESTNET <PlayerId> <Subcommand> [Args]\n" +
            "Subcommands:\n" +
            "  TESTNET <PlayerId> hide [ObserverId|all]       - Hides target player from observer(s)\n" +
            "  TESTNET <PlayerId> show [ObserverId|all]       - Reveals target player to observer(s)\n" +
            "  TESTNET <PlayerId> fakeapp <Role> [ObserverId] - Spoofs target's role appearance\n" +
            "  TESTNET <PlayerId> fakenick <Nick>             - Spoofs target's nickname for sender/all\n" +
            "  TESTNET <PlayerId> fakebadge <Color> <Text>    - Spoofs target's badge for sender/all\n" +
            "  TESTNET <PlayerId> fakescale <Scale>           - Spoofs target's scale for sender/all\n" +
            "  TESTNET <PlayerId> ghostpickup <Item>          - Spawns a pickup visible ONLY to target\n" +
            "  TESTNET <PlayerId> fakedoor <open|close>       - Spoofs doors in target's room ONLY for target\n" +
            "  TESTNET <PlayerId> resync [ObserverId|all]     - Resynchronizes player & doors back to server values\n" +
            "  TESTNET <PlayerId> ac [on|off|status]          - Toggles Behavioral Anti-Cheat telemetry";

        string action = !string.IsNullOrEmpty(ctx.XValue) ? ctx.XValue.Trim().ToLowerInvariant() : string.Empty;
        string arg = !string.IsNullOrEmpty(ctx.Reason) ? ctx.Reason.Trim() : string.Empty;

        if (action == "ac" || action == "anticheat")
        {
            if (!string.IsNullOrEmpty(arg))
            {
                AntiCheatTelemetryEnabled = ParseToggle(arg.ToLowerInvariant(), AntiCheatTelemetryEnabled);
            }

            ctx.Reply($"[TESTNET] Behavioral Anti-Cheat Telemetry (Silent Aim / Spinbot / Pitch / Desync): {(AntiCheatTelemetryEnabled ? "ENABLED" : "DISABLED")}", true);
            return;
        }

        if (ctx.Targets.Count == 0 || string.IsNullOrEmpty(action))
        {
            ctx.Reply(usage, false);
            return;
        }

        Player target = ctx.Targets[0];

        switch (action)
        {
            case "hide":
            {
                if (string.IsNullOrEmpty(arg) || string.Equals(arg, "all", StringComparison.OrdinalIgnoreCase))
                {
                    target.HideFromAll();
                    ctx.Reply($"[TESTNET] Hidden {target.Nickname} from ALL players on the server.", true);
                }
                else if (int.TryParse(arg, out int obsId) && Player.Get(obsId) is Player observer)
                {
                    target.HideFrom(observer);
                    ctx.Reply($"[TESTNET] Hidden {target.Nickname} from observer {observer.Nickname} (ID: {observer.Id}).", true);
                }
                else if (ctx.Sender != null && ctx.Sender != target)
                {
                    target.HideFrom(ctx.Sender);
                    ctx.Reply($"[TESTNET] Hidden {target.Nickname} from you ({ctx.Sender.Nickname}).", true);
                }
                else
                {
                    ctx.Reply("Specify a valid ObserverId or 'all': TESTNET <PlayerId> hide <ObserverId|all>", false);
                }

                break;
            }

            case "show":
            case "unhide":
            {
                if (string.IsNullOrEmpty(arg) || string.Equals(arg, "all", StringComparison.OrdinalIgnoreCase))
                {
                    target.ShowToAll();
                    ctx.Reply($"[TESTNET] Revealed {target.Nickname} to ALL players on the server.", true);
                }
                else if (int.TryParse(arg, out int obsId) && Player.Get(obsId) is Player observer)
                {
                    target.ShowTo(observer);
                    ctx.Reply($"[TESTNET] Revealed {target.Nickname} to observer {observer.Nickname} (ID: {observer.Id}).", true);
                }
                else if (ctx.Sender != null)
                {
                    target.ShowTo(ctx.Sender);
                    ctx.Reply($"[TESTNET] Revealed {target.Nickname} to you ({ctx.Sender.Nickname}).", true);
                }
                else
                {
                    ctx.Reply("Specify a valid ObserverId or 'all': TESTNET <PlayerId> show <ObserverId|all>", false);
                }

                break;
            }

            case "fakeapp":
            case "appearance":
            {
                string[] parts = arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0 || !RoleType.TryParse(parts[0], out RoleType fakeRole))
                {
                    ctx.Reply("Usage: TESTNET <PlayerId> fakeapp <RoleType> [ObserverId]", false);
                    return;
                }

                if (parts.Length > 1 && int.TryParse(parts[1], out int obsId) && Player.Get(obsId) is Player observer)
                {
                    target.ChangeAppearance(fakeRole, observer);
                    ctx.Reply($"[TESTNET] Changed {target.Nickname}'s appearance to {fakeRole} ONLY for {observer.Nickname}!", true);
                }
                else
                {
                    target.ChangeAppearance(fakeRole);
                    ctx.Reply($"[TESTNET] Changed {target.Nickname}'s appearance to {fakeRole} for all other players (real role remains {target.RoleType})!", true);
                }

                break;
            }

            case "fakenick":
            {
                if (string.IsNullOrEmpty(arg))
                {
                    ctx.Reply("Usage: TESTNET <PlayerId> fakenick <FakeNickname>", false);
                    return;
                }

                target.SendFakeNickname(arg);
                ctx.Reply($"[TESTNET] Sent fake nickname '{arg}' for {target.Nickname} to all players!", true);
                break;
            }

            case "fakebadge":
            {
                string[] parts = arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2)
                {
                    ctx.Reply("Usage: TESTNET <PlayerId> fakebadge <Color> <BadgeText>\nExample: TESTNET 1 fakebadge red Sigma Admin", false);
                    return;
                }

                string color = parts[0];
                string text = string.Join(" ", parts, 1, parts.Length - 1);
                target.SendFakeBadge(text, color);
                ctx.Reply($"[TESTNET] Sent fake badge [{text}] ({color}) for {target.Nickname}!", true);
                break;
            }

            case "fakescale":
            {
                string[] parts = arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (!TryParseScale(parts, 0, out float sx, out float sy, out float sz))
                {
                    ctx.Reply("Usage: TESTNET <PlayerId> fakescale <UniformScale | X Y Z>", false);
                    return;
                }

                if (ctx.Sender != null)
                {
                    target.SendFakeScale(sx, sy, sz, ctx.Sender);
                    ctx.Reply($"[TESTNET] Sent fake scale ({sx}, {sy}, {sz}) for {target.Nickname} to you ({ctx.Sender.Nickname})!", true);
                }
                else
                {
                    target.SendFakeScale(sx, sy, sz);
                    ctx.Reply($"[TESTNET] Sent fake scale ({sx}, {sy}, {sz}) for {target.Nickname} to all players!", true);
                }

                break;
            }

            case "ghostpickup":
            case "privatepickup":
            {
                if (string.IsNullOrEmpty(arg) || !ItemType.TryParse(arg, out ItemType itemType) || itemType == ItemType.None)
                {
                    ctx.Reply("Usage: TESTNET <PlayerId> ghostpickup <ItemNameOrId>\nExample: TESTNET 1 ghostpickup o5", false);
                    return;
                }

                Pickup spawned = Pickup.SpawnFor(itemType, target);
                if (spawned == null)
                {
                    ctx.Reply($"Failed to spawn ghost pickup '{itemType}'.", false);
                    return;
                }

                ctx.Reply($"[TESTNET] Spawned ghost pickup '{itemType}' (#{spawned.Serial}) visible ONLY to {target.Nickname}!", true);
                break;
            }

            case "fakedoor":
            {
                bool fakeOpen = !string.Equals(arg, "close", StringComparison.OrdinalIgnoreCase) &&
                                !string.Equals(arg, "closed", StringComparison.OrdinalIgnoreCase) &&
                                !string.Equals(arg, "false", StringComparison.OrdinalIgnoreCase);

                Room curRoom = target.Room;
                IEnumerable<Door> doors = curRoom != null ? curRoom.Doors : Door.List;
                int count = 0;
                foreach (Door d in doors)
                {
                    d.SendFakeState(fakeOpen, target);
                    count++;
                    if (curRoom == null && count >= 10)
                        break;
                }

                if (count == 0)
                {
                    foreach (Door d in Door.List)
                    {
                        d.SendFakeState(fakeOpen, target);
                        if (++count >= 10)
                            break;
                    }
                }

                ctx.Reply($"[TESTNET] Sent fake door state (IsOpen={fakeOpen}) for {count} door(s) ONLY to {target.Nickname}!", true);
                break;
            }

            case "resync":
            case "sync":
            {
                if (int.TryParse(arg, out int obsId) && Player.Get(obsId) is Player observer)
                {
                    target.Resync(observer);
                    foreach (Door d in Door.List)
                    {
                        d.Resync(observer);
                    }

                    ctx.Reply($"[TESTNET] Resynchronized {target.Nickname} and all doors back to server state for {observer.Nickname}!", true);
                }
                else
                {
                    target.ResyncToAll();
                    foreach (Door d in Door.List)
                    {
                        d.Resync(target);
                    }

                    ctx.Reply($"[TESTNET] Resynchronized {target.Nickname} (visibility, appearance, nick, badge, scale, position) and all doors back to real server state!", true);
                }

                break;
            }

            default:
                ctx.Reply(usage, false);
                break;
        }
    }

    private void OnTest914Command(RaContext ctx)
    {
        const string usage =
            "Usage: TEST914 <status|start|knob [Rough|Coarse|OneToOne|Fine|VeryFine]|mode [Dropped|Inventory|DroppedAndInventory|DroppedAndPlayerTeleport|Held|DroppedAndHeld]|lock|unlock|open|close|upgradenow|tpintake [PlayerId]|tpoutput [PlayerId]|recipe <Item> [Knob]>";

        string sub = ctx.Arguments != null && ctx.Arguments.Length > 1
            ? ctx.Arguments[1].Trim().ToLowerInvariant()
            : "status";

        string arg = ctx.Arguments != null && ctx.Arguments.Length > 2
            ? ctx.Arguments[2].Trim()
            : string.Empty;

        switch (sub)
        {
            case "status":
            case "info":
            {
                List<Player> inPlayers = Scp914.GetPlayersInIntake();
                List<Pickup> inPickups = Scp914.GetPickupsInIntake();
                List<Player> outPlayers = Scp914.GetPlayersInOutput();
                List<Pickup> outPickups = Scp914.GetPickupsInOutput();
                ctx.Reply(
                    $"[TEST914 Status]\n" +
                    $"  KnobStatus: {Scp914.KnobStatus}\n" +
                    $"  ConfigMode: {Scp914.ConfigMode}\n" +
                    $"  IsWorking:  {Scp914.IsWorking}\n" +
                    $"  IsLocked:   {Scp914.IsLocked}\n" +
                    $"  Intake:     ({Scp914.IntakePositionX:0.1}, {Scp914.IntakePositionY:0.1}, {Scp914.IntakePositionZ:0.1}) | Players: {inPlayers.Count}, Pickups: {inPickups.Count}\n" +
                    $"  Output:     ({Scp914.OutputPositionX:0.1}, {Scp914.OutputPositionY:0.1}, {Scp914.OutputPositionZ:0.1}) | Players: {outPlayers.Count}, Pickups: {outPickups.Count}",
                    true);
                break;
            }

            case "start":
            case "activate":
            case "run":
            {
                Scp914.Activate();
                ctx.Reply($"[TEST914] Activated SCP-914 on setting {Scp914.KnobStatus}!", true);
                break;
            }

            case "knob":
            case "setting":
            {
                if (string.IsNullOrEmpty(arg))
                {
                    Scp914.ChangeKnobStatus();
                    ctx.Reply($"[TEST914] Cycled SCP-914 knob to {Scp914.KnobStatus}.", true);
                }
                else if (TryParseEnum(arg, out Scp914KnobSetting parsedKnob))
                {
                    Scp914.KnobStatus = parsedKnob;
                    ctx.Reply($"[TEST914] Set SCP-914 knob to {Scp914.KnobStatus}.", true);
                }
                else
                {
                    ctx.Reply("Invalid knob setting! Valid: Rough, Coarse, OneToOne, Fine, VeryFine (or 0-4).", false);
                }

                break;
            }

            case "mode":
            {
                if (TryParseEnum(arg, out Scp914Mode parsedMode))
                {
                    Scp914.ConfigMode = parsedMode;
                    ctx.Reply($"[TEST914] Set SCP-914 ConfigMode to {Scp914.ConfigMode}.", true);
                }
                else
                {
                    ctx.Reply($"Current ConfigMode: {Scp914.ConfigMode}. Valid: Dropped, Inventory, DroppedAndInventory, DroppedAndPlayerTeleport, Held, DroppedAndHeld.", false);
                }

                break;
            }

            case "lock":
                Scp914.IsLocked = true;
                ctx.Reply("[TEST914] SCP-914 interactions are now LOCKED.", true);
                break;

            case "unlock":
                Scp914.IsLocked = false;
                ctx.Reply("[TEST914] SCP-914 interactions are now UNLOCKED.", true);
                break;

            case "open":
                Scp914.OpenDoors();
                ctx.Reply("[TEST914] Opened SCP-914 chamber doors.", true);
                break;

            case "close":
                Scp914.CloseDoors();
                ctx.Reply("[TEST914] Closed SCP-914 chamber doors.", true);
                break;

            case "upgradenow":
            case "instant":
                Scp914.UpgradeNow();
                ctx.Reply($"[TEST914] Immediately upgraded all items/players in Intake on setting {Scp914.KnobStatus}!", true);
                break;

            case "tpintake":
            case "tpin":
            {
                Player target = int.TryParse(arg, out int pid) ? Player.Get(pid) : ctx.Sender;
                if (target == null)
                {
                    ctx.Reply("Specify a valid PlayerId (or run in-game)!", false);
                    return;
                }

                Scp914.TeleportToIntake(target);
                ctx.Reply($"[TEST914] Teleported {target.Nickname} into SCP-914 Intake chamber!", true);
                break;
            }

            case "tpoutput":
            case "tpout":
            {
                Player target = int.TryParse(arg, out int pid) ? Player.Get(pid) : ctx.Sender;
                if (target == null)
                {
                    ctx.Reply("Specify a valid PlayerId (or run in-game)!", false);
                    return;
                }

                Scp914.TeleportToOutput(target);
                ctx.Reply($"[TEST914] Teleported {target.Nickname} into SCP-914 Output chamber!", true);
                break;
            }

            case "recipe":
            {
                if (!ItemType.TryParse(arg, out ItemType inputItem) || inputItem == ItemType.None)
                {
                    ctx.Reply("Usage: TEST914 recipe <ItemNameOrId> [KnobSetting]", false);
                    return;
                }

                Scp914KnobSetting knob = Scp914.KnobStatus;
                if (ctx.Arguments != null && ctx.Arguments.Length > 3 &&
                    TryParseEnum(ctx.Arguments[3].Trim(), out Scp914KnobSetting customKnob))
                {
                    knob = customKnob;
                }

                ItemType outputItem = Scp914.GetOutputItemType(inputItem, knob);
                ctx.Reply($"[TEST914 Recipe] {inputItem} + {knob} => {outputItem}", true);
                break;
            }

            default:
                ctx.Reply(usage, false);
                break;
        }
    }

    private static bool TryParseEnum<TEnum>(string value, out TEnum result)
        where TEnum : struct
    {
        result = default;
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        try
        {
            result = (TEnum)Enum.Parse(typeof(TEnum), value, true);
            return Enum.IsDefined(typeof(TEnum), result);
        }
        catch
        {
            return false;
        }
    }
}
