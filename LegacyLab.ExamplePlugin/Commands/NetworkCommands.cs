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

public partial class ExamplePlugin
{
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
}
