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
    /// Custom Remote Admin command to test and verify event cancellation (Shooting, Reloading, Using, Throwing).
    /// <para>
    /// Usage: EVENTBLOCK &lt;status|shoot|reload|use|throw|all|clear&gt; [on|off]
    /// </para>
    /// </summary>
    /// <param name="context">The command context.</param>
    [Command("EVENTBLOCK", CommandType.RemoteAdmin, Aliases = new[] { "eblock", "testblock" }, Description = "Toggles event cancellation for testing: shoot, reload, use, throw, mute, hurt, die, role, escape, all, or status.", Usage = "status/shoot/reload/use/throw/mute/hurt/die/role/escape/all/clear [on/off]")]
    private void OnEventBlockCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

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

            case "ban":
            case "banning":
                BlockBanning = ParseToggle(toggle, BlockBanning);
                ctx.Reply($"[EVENTBLOCK] Block Banning: {(BlockBanning ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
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

            case "racmd":
            case "ra":
                BlockRaCommands = ParseToggle(toggle, BlockRaCommands);
                ctx.Reply($"[EVENTBLOCK] Block RA commands (except EVENTBLOCK): {(BlockRaCommands ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "exception":
            case "exceptions":
                ThrowInHandlers = ParseToggle(toggle, ThrowInHandlers);
                ctx.Reply($"[EVENTBLOCK] Throw in command handlers: {(ThrowInHandlers ? "ON" : "OFF")}", true);
                break;

            case "cuff":
            case "handcuff":
                BlockCuffing = ParseToggle(toggle, BlockCuffing);
                ctx.Reply($"[EVENTBLOCK] Block Handcuffing: {(BlockCuffing ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "grenade":
            case "grenades":
                BlockGrenades = ParseToggle(toggle, BlockGrenades);
                ctx.Reply($"[EVENTBLOCK] Block Grenade Explosions: {(BlockGrenades ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "flash":
                BlockFlash = ParseToggle(toggle, BlockFlash);
                ctx.Reply($"[EVENTBLOCK] Block Flashbang Blinding (v11+): {(BlockFlash ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "locker":
            case "lockers":
                BlockLockers = ParseToggle(toggle, BlockLockers);
                ctx.Reply($"[EVENTBLOCK] Block Lockers: {(BlockLockers ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "generator":
            case "generators":
            case "gen":
                BlockGenerators = ParseToggle(toggle, BlockGenerators);
                ctx.Reply($"[EVENTBLOCK] Block Generators (v8+): {(BlockGenerators ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "ragdoll":
            case "body":
                BlockRagdolls = ParseToggle(toggle, BlockRagdolls);
                ctx.Reply($"[EVENTBLOCK] Block Ragdolls: {(BlockRagdolls ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "uncuff":
                BlockUncuffing = ParseToggle(toggle, BlockUncuffing);
                ctx.Reply($"[EVENTBLOCK] Block Uncuffing (manual only): {(BlockUncuffing ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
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
                BlockBanning = allState;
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
                BlockBanning = false;
                BlockRaCommands = false;
                ThrowInHandlers = false;
                BlockCuffing = false;
                BlockUncuffing = false;
                BlockRagdolls = false;
                BlockGrenades = false;
                BlockFlash = false;
                BlockLockers = false;
                BlockGenerators = false;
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
                    $"  SCP-914: {(BlockScp914 ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Banning: {(BlockBanning ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  RA commands: {(BlockRaCommands ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Throw in command handlers: {(ThrowInHandlers ? "ON" : "OFF")}\n" +
                    $"  Handcuffing: {(BlockCuffing ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Uncuffing (manual): {(BlockUncuffing ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Ragdolls: {(BlockRagdolls ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Grenade explosions: {(BlockGrenades ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Flashbang blinding (v11+): {(BlockFlash ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Lockers: {(BlockLockers ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Generators (v8+): {(BlockGenerators ? "BLOCKED" : "ALLOWED")}\n\n" +
                    $"Usage: EVENTBLOCK <status|shoot|reload|use|throw|pickup|drop|mute|hurt|die|role|escape|elevator|tesla|respawn|914|ban|racmd|exception|cuff|uncuff|ragdoll|grenade|flash|locker|generator|all|clear> [on|off]",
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
}
