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
    [Command("TESTMAP", CommandType.RemoteAdmin, Aliases = new[] { "tmap" }, Description = "Tests Map wrapper methods (seed, rooms, clearpickups, clearragdolls, status).", Usage = "seed/rooms/clearpickups/clearragdolls/status")]
    private void OnTestMapCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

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

    [Command("TESTROOM", CommandType.RemoteAdmin, Aliases = new[] { "troom" }, Description = "Tests Room wrapper and RelativePosition (list, tp, info, relpos).", Usage = "list/tp/info/relpos [RoomType|PlayerId]")]
    private void OnTestRoomCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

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
}
