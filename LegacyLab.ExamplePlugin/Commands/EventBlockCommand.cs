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
    [Command("EVENTBLOCK", CommandType.RemoteAdmin, Aliases = new[] { "eblock", "testblock" }, Description = "Toggles event cancellation for testing: shoot, reload, use, throw, mute, hurt, die, role, escape, all, or status.", Usage = "status/shoot/reload/use/throw/mute/hurt/die/role/escape/.../revive/enrage/contain/pocket/pdescape/pddeath/079exp/079boost/079level/079door/079lock/079tesla/079elevator/079lockdown/079speaker/106portal/106tp/106stalk/096target/096charge/096pry/173tantrum/173breakneck/173blink/939cloud/939lunge/049sense/049call/all/clear [on/off]")]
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

            case "revive":
            case "reviving":
            case "049":
                BlockReviving = ParseToggle(toggle, BlockReviving);
                ctx.Reply($"[EVENTBLOCK] Block SCP-049 Reviving: {(BlockReviving ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "enrage":
            case "rage":
            case "096":
                BlockEnraging = ParseToggle(toggle, BlockEnraging);
                ctx.Reply($"[EVENTBLOCK] Block SCP-096 Enraging: {(BlockEnraging ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "contain":
            case "femur":
            case "106":
                BlockContaining = ParseToggle(toggle, BlockContaining);
                ctx.Reply($"[EVENTBLOCK] Block SCP-106 Recontainment (v5-v11): {(BlockContaining ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "pocket":
            case "pd":
                BlockPocketEntering = ParseToggle(toggle, BlockPocketEntering);
                ctx.Reply($"[EVENTBLOCK] Block Pocket Dimension Entering (106 attack): {(BlockPocketEntering ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "pdescape":
                BlockPocketEscaping = ParseToggle(toggle, BlockPocketEscaping);
                ctx.Reply($"[EVENTBLOCK] Block Pocket Dimension Escaping (v6+): {(BlockPocketEscaping ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "pddeath":
                BlockPocketDeath = ParseToggle(toggle, BlockPocketDeath);
                ctx.Reply($"[EVENTBLOCK] Block Pocket Dimension Death (v6+): {(BlockPocketDeath ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "079exp":
                Block079Experience = ParseToggle(toggle, Block079Experience);
                ctx.Reply($"[EVENTBLOCK] SCP-079 Experience: {(Block079Experience ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "079boost":
                Boost079Experience = ParseToggle(toggle, Boost079Experience);
                ctx.Reply($"[EVENTBLOCK] SCP-079 x10 Experience: {(Boost079Experience ? "ON (x10)" : "OFF (x1)")}", true);
                break;

            case "079level":
                Block079Level = ParseToggle(toggle, Block079Level);
                ctx.Reply($"[EVENTBLOCK] SCP-079 Level Up: {(Block079Level ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "079door":
                Block079Door = ParseToggle(toggle, Block079Door);
                ctx.Reply($"[EVENTBLOCK] SCP-079 Door: {(Block079Door ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "079lock":
                Block079DoorLock = ParseToggle(toggle, Block079DoorLock);
                ctx.Reply($"[EVENTBLOCK] SCP-079 Door Lock: {(Block079DoorLock ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "079tesla":
                Block079Tesla = ParseToggle(toggle, Block079Tesla);
                ctx.Reply($"[EVENTBLOCK] SCP-079 Tesla: {(Block079Tesla ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "079elevator":
            case "079lift":
                Block079Elevator = ParseToggle(toggle, Block079Elevator);
                ctx.Reply($"[EVENTBLOCK] SCP-079 Elevator: {(Block079Elevator ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "079lockdown":
                Block079Lockdown = ParseToggle(toggle, Block079Lockdown);
                ctx.Reply($"[EVENTBLOCK] SCP-079 Lockdown: {(Block079Lockdown ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "079speaker":
                Block079Speaker = ParseToggle(toggle, Block079Speaker);
                ctx.Reply($"[EVENTBLOCK] SCP-079 Speaker (v8-v11): {(Block079Speaker ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "106portal":
                Block106Portal = ParseToggle(toggle, Block106Portal);
                ctx.Reply($"[EVENTBLOCK] Block SCP-106 Portal (v5-v11): {(Block106Portal ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "106tp":
                Block106Teleport = ParseToggle(toggle, Block106Teleport);
                ctx.Reply($"[EVENTBLOCK] Block SCP-106 Teleport / Hunter's Atlas: {(Block106Teleport ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "106stalk":
                Block106Stalk = ParseToggle(toggle, Block106Stalk);
                ctx.Reply($"[EVENTBLOCK] Block SCP-106 Stalk (v12+): {(Block106Stalk ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "096target":
                Block096Target = ParseToggle(toggle, Block096Target);
                ctx.Reply($"[EVENTBLOCK] Block SCP-096 Targets (v10+): {(Block096Target ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "096charge":
                Block096Charge = ParseToggle(toggle, Block096Charge);
                ctx.Reply($"[EVENTBLOCK] Block SCP-096 Charge (v10+): {(Block096Charge ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "096pry":
                Block096Pry = ParseToggle(toggle, Block096Pry);
                ctx.Reply($"[EVENTBLOCK] Block SCP-096 Prying Gates (v10+): {(Block096Pry ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "173tantrum":
                Block173Tantrum = ParseToggle(toggle, Block173Tantrum);
                ctx.Reply($"[EVENTBLOCK] Block SCP-173 Tantrum (v11+): {(Block173Tantrum ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "173breakneck":
                Block173Breakneck = ParseToggle(toggle, Block173Breakneck);
                ctx.Reply($"[EVENTBLOCK] Block SCP-173 Breakneck (v11+): {(Block173Breakneck ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "173blink":
                Block173Blink = ParseToggle(toggle, Block173Blink);
                ctx.Reply($"[EVENTBLOCK] Block SCP-173 Blink (v11+): {(Block173Blink ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "939cloud":
                Block939Cloud = ParseToggle(toggle, Block939Cloud);
                ctx.Reply($"[EVENTBLOCK] Block SCP-939 Amnestic Cloud (v12+): {(Block939Cloud ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "939lunge":
                Block939Lunge = ParseToggle(toggle, Block939Lunge);
                ctx.Reply($"[EVENTBLOCK] Block SCP-939 Lunge (v12+): {(Block939Lunge ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "049sense":
                Block049Sense = ParseToggle(toggle, Block049Sense);
                ctx.Reply($"[EVENTBLOCK] Block SCP-049 Sense (v12+): {(Block049Sense ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
                break;

            case "049call":
                Block049Call = ParseToggle(toggle, Block049Call);
                ctx.Reply($"[EVENTBLOCK] Block SCP-049 Call (v12+): {(Block049Call ? "ON (BLOCKED)" : "OFF (ALLOWED)")}", true);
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
                BlockReviving = false;
                BlockEnraging = false;
                BlockContaining = false;
                BlockPocketEntering = false;
                BlockPocketEscaping = false;
                BlockPocketDeath = false;
                Block079Experience = false;
                Boost079Experience = false;
                Block079Level = false;
                Block079Door = false;
                Block079DoorLock = false;
                Block079Tesla = false;
                Block079Elevator = false;
                Block079Lockdown = false;
                Block079Speaker = false;
                Block106Portal = false;
                Block106Teleport = false;
                Block106Stalk = false;
                Block096Target = false;
                Block096Charge = false;
                Block096Pry = false;
                Block173Tantrum = false;
                Block173Breakneck = false;
                Block173Blink = false;
                Block939Cloud = false;
                Block939Lunge = false;
                Block049Sense = false;
                Block049Call = false;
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
                    $"  Generators (v8+): {(BlockGenerators ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-049 Reviving: {(BlockReviving ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-096 Enraging: {(BlockEnraging ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-106 Recontainment (v5-v11): {(BlockContaining ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Pocket Dimension Entering (106 attack): {(BlockPocketEntering ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Pocket Dimension Escaping (v6+): {(BlockPocketEscaping ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  Pocket Dimension Death (v6+): {(BlockPocketDeath ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-079 Experience: {(Block079Experience ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-079 x10 Experience: {(Boost079Experience ? "x10" : "x1")}\n" +
                    $"  SCP-079 Level Up: {(Block079Level ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-079 Door: {(Block079Door ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-079 Door Lock: {(Block079DoorLock ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-079 Tesla: {(Block079Tesla ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-079 Elevator: {(Block079Elevator ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-079 Lockdown: {(Block079Lockdown ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-079 Speaker (v8-v11): {(Block079Speaker ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-106 Portal (v5-v11): {(Block106Portal ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-106 Teleport / Hunter's Atlas: {(Block106Teleport ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-106 Stalk (v12+): {(Block106Stalk ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-096 Targets (v10+): {(Block096Target ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-096 Charge (v10+): {(Block096Charge ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-096 Prying Gates (v10+): {(Block096Pry ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-173 Tantrum (v11+): {(Block173Tantrum ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-173 Breakneck (v11+): {(Block173Breakneck ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-173 Blink (v11+): {(Block173Blink ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-939 Amnestic Cloud (v12+): {(Block939Cloud ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-939 Lunge (v12+): {(Block939Lunge ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-049 Sense (v12+): {(Block049Sense ? "BLOCKED" : "ALLOWED")}\n" +
                    $"  SCP-049 Call (v12+): {(Block049Call ? "BLOCKED" : "ALLOWED")}\n\n" +
                    $"Usage: EVENTBLOCK <status|shoot|reload|use|throw|pickup|drop|mute|hurt|die|role|escape|elevator|tesla|respawn|914|ban|racmd|exception|cuff|uncuff|ragdoll|grenade|flash|locker|generator|revive|enrage|contain|pocket|pdescape|pddeath|079exp|079boost|079level|079door|079lock|079tesla|079elevator|079lockdown|079speaker|106portal|106tp|106stalk|096target|096charge|096pry|173tantrum|173breakneck|173blink|939cloud|939lunge|049sense|049call|all|clear> [on|off]",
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
