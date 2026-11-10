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
    [Command("TESTDOORS", CommandType.RemoteAdmin, Aliases = new[] { "tdoors" }, Description = "Tests Door wrapper methods across the map (open, close, lock, unlock, count).", Usage = "open/close/lock/unlock/count")]
    private void OnTestDoorsCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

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

    [Command("TESTWARHEAD", CommandType.RemoteAdmin, Aliases = new[] { "twarhead" }, Description = "Tests Warhead wrapper methods (start, stop, detonate, lever, button, status).", Usage = "start/stop/detonate/lever/button/status")]
    private void OnTestWarheadCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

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

    [Command("TESTINTERCOM", CommandType.RemoteAdmin, Aliases = new[] { "ticom" }, Description = "Tests Intercom wrapper methods (reset, text, status).", Usage = "reset/text/status [message]")]
    private void OnTestIntercomCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

        string action = string.IsNullOrEmpty(ctx.XValue) ? "status" : ctx.XValue.Trim().ToLowerInvariant();
        switch (action)
        {
            case "reset":
                Intercom.Reset();
                ctx.Reply("Intercom reset via Intercom.Reset()!", true);
                break;

            case "text":
                string newText = string.IsNullOrEmpty(ctx.Reason) ? "LegacyLab Intercom" : ctx.Reason.Trim();
                Intercom.CustomText = newText;
                ctx.Reply($"Intercom text set to: '{newText}' via Intercom.CustomText!", true);
                break;

            default:
                string speakerInfo = Intercom.Speaker != null ? $"{Intercom.Speaker.Nickname} (ID: {Intercom.Speaker.Id})" : "None";
                ctx.Reply($"Intercom Status: Speaker={speakerInfo}, IsSpeaking={Intercom.IsSpeaking}, RemainingCooldown={Intercom.RemainingCooldown:0.#}s, SpeechRemainingTime={Intercom.SpeechRemainingTime:0.#}s, CustomText='{Intercom.CustomText}'", true);
                break;
        }
    }

    [Command("TESTDECONT", CommandType.RemoteAdmin, Aliases = new[] { "tdecont" }, Description = "Tests LCZ Decontamination wrapper methods (force, enable, disable, status).", Usage = "force/enable/disable/status")]
    private void OnTestDecontCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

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

    [Command("TESTELEVATOR", CommandType.RemoteAdmin, Aliases = new[] { "telv", "tlift" }, Description = "Tests Elevator wrapper methods (use, lock, unlock, status).", Usage = "use/lock/unlock/status")]
    private void OnTestElevatorCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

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

    [Command("TESTTESLA", CommandType.RemoteAdmin, Aliases = new[] { "ttesla" }, Description = "Tests TeslaGate wrapper methods (trigger, burst, status).", Usage = "trigger/burst/status")]
    private void OnTestTeslaCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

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

    [Command("TEST914", CommandType.RemoteAdmin, Aliases = new[] { "t914", "scp914" }, Description = "Tests SCP-914 Manager API (status, start, knob, mode, lock, unlock, open, close, upgradenow, tpintake, tpoutput, recipe).", Usage = "status/start/knob/mode/lock/unlock/open/close/upgradenow/tpintake/tpoutput/recipe [Args]")]
    private void OnTest914Command(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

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
}
