using System;
using System.Collections.Generic;
using System.Text;

using LegacyLab.API.Enums;
using LegacyLab.API.Enums.Plugin;
using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.Patches.RemoteAdmin;
using LegacyLab.API.Features;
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

/// <summary>
/// A minimal example plugin demonstrating how to use the plugin loader and event handlers.
/// </summary>
public partial class ExamplePlugin : Plugin<ExampleConfig>
{
    /// <inheritdoc />
    public override string Author => "Mistaken Development";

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

        // Example: Test the PlayerSpawning event by moving every spawn to a stored position (v6+).
        // Usage: SPAWNPOS <PlayerId> | SPAWNPOS clear
        Hooks.Register(
            "SPAWNPOS",
            OnSpawnPosCommand,
            description: "Moves every spawn to a player's current position (PlayerSpawning test), or 'clear' to undo.",
            usage: new[] { "%player%/clear" });

        // Example: List spectators and whom they watch (Player.SpectatedPlayer, v11+).
        Hooks.Register(
            "SPECTATORS",
            OnSpectatorsCommand,
            description: "Lists dead players and whom their client is spectating (v11+).");

        // Example: List handcuffed players and their cuffers (Player.Cuffer / IsCuffed, all versions).
        Hooks.Register(
            "CUFFS",
            OnCuffsCommand,
            description: "Lists handcuffed players and who cuffed them.");

        // Example: Test the Timing scheduler (delayed, periodic, coroutine, cross-thread, exceptions, round restart).
        Hooks.Register(
            "TIMING",
            OnTimingCommand,
            description: "Tests the Timing scheduler.",
            usage: new[] { "delay/repeat/countdown/thread/throw/restart/status/cancel", "[args]" });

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
            description: "Tests networking & desync (hide, show, fakeapp, fakenick, fakebadge, fakescale, ghostpickup, fakedoor, resync).",
            usage: new[] { "%player%", "hide/show/fakeapp/fakenick/fakebadge/fakescale/ghostpickup/fakedoor/resync", "[Args]" },
            aliases: new[] { "tnet", "desync" });

        Hooks.Register(
            "TEST914",
            OnTest914Command,
            description: "Tests SCP-914 Manager API (status, start, knob, mode, lock, unlock, open, close, upgradenow, tpintake, tpoutput, recipe).",
            usage: new[] { "status/start/knob/mode/lock/unlock/open/close/upgradenow/tpintake/tpoutput/recipe", "[Args]" },
            aliases: new[] { "t914", "scp914" });

        Hooks.Register(
            "TESTHUD",
            OnTestHudCommand,
            description: "Tests the HUD hint framework (demo, text, timed, dynamic, global, gamehint, remove, clear, status, debug, raw, plain, probe).",
            usage: new[] { "%player%", "demo/text/timed/dynamic/global/gamehint/remove/clear/status/debug/raw/plain/probe", "[Text]" },
            aliases: new[] { "thud" },
            permission: "exampleplugin.hud"); // Example: only groups granted this node (see permissions.yml) may use it.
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

    public static bool BlockBanning { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether every Remote Admin command except EVENTBLOCK is blocked (see <see cref="CommandTestEvents"/>).
    /// </summary>
    public static bool BlockRaCommands { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="ThrowingTestEvents"/> throws from command handlers.
    /// </summary>
    public static bool ThrowInHandlers { get; set; }

    public static bool BlockCuffing { get; set; }

    public static bool BlockUncuffing { get; set; }

    public static bool BlockRagdolls { get; set; }

    public static bool BlockGrenades { get; set; }

    public static bool BlockFlash { get; set; }

    public static bool BlockLockers { get; set; }

    public static bool BlockGenerators { get; set; }
}
