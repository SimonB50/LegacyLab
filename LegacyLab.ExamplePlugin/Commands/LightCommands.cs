using System;
using System.Globalization;

using LegacyLab.API.Enums;
using LegacyLab.API.Features.Commands;

using Map = LegacyLab.API.Features.Wrappers.Map;
using Room = LegacyLab.API.Features.Wrappers.Room;

namespace LegacyLab.ExamplePlugin;

public partial class ExamplePlugin
{
    private const string LightsUsage = "status | on/off [target] | blackout <seconds> [target] | intensity <x> [target] | color <r> <g> <b> [target] | color <#hex> [target] | reset [target]   (target: all/here/lcz/hcz/ez/surface; color components 0-1)";

    [Command("LIGHTS", CommandType.RemoteAdmin, Aliases = new[] { "light" }, Description = "Tests Room/Map light control (on/off, blackout, intensity, color).", Usage = LightsUsage)]
    private void OnLightsCommand(CommandContext ctx)
    {
        string action = ctx.GetArgument(0, "status").ToLowerInvariant();
        switch (action)
        {
            case "on":
            case "off":
                ApplyLights(ctx, ctx.GetArgument(1), room => SetLights(room, action == "on"), zone => Map.SetLightsEnabled(action == "on", zone), $"lights {action}");
                break;

            case "blackout":
                if (!TryParseFloat(ctx.GetArgument(1), out float seconds))
                {
                    ctx.Reply("Usage: LIGHTS blackout <seconds> [target]", false);
                    return;
                }

                ApplyLights(ctx, ctx.GetArgument(2), room => room.Blackout(seconds), zone => Map.Blackout(seconds, zone), $"blackout for {seconds}s");
                break;

            case "intensity":
                if (!TryParseFloat(ctx.GetArgument(1), out float intensity))
                {
                    ctx.Reply("Usage: LIGHTS intensity <multiplier> [target]  (1 = normal)", false);
                    return;
                }

                ApplyLights(ctx, ctx.GetArgument(2), room => room.SetLightIntensity(intensity), zone => Map.SetLightIntensity(intensity, zone), $"intensity {intensity}");
                break;

            case "color":
            case "colour":
                string first = ctx.GetArgument(1);
                if (TryParseFloat(first, out float r) && TryParseFloat(ctx.GetArgument(2), out float g) && TryParseFloat(ctx.GetArgument(3), out float b))
                {
                    ApplyLights(ctx, ctx.GetArgument(4), room => room.SetLightColor(r, g, b), zone => Map.SetLightColor(r, g, b, zone), $"color ({r}, {g}, {b})");
                }
                else if (!string.IsNullOrEmpty(first))
                {
                    ApplyLights(ctx, ctx.GetArgument(2), room => room.SetLightColor(first), zone => Map.SetLightColor(first, zone), $"color {first}");
                }
                else
                {
                    ctx.Reply("Usage: LIGHTS color <r> <g> <b> [target]  or  LIGHTS color <#hex|name> [target]", false);
                }

                break;

            case "reset":
                ApplyLights(ctx, ctx.GetArgument(1), room => room.ResetLightColor() | room.SetLightIntensity(1f) | SetLights(room, true), zone => Map.ResetLightColor(zone) | Map.SetLightIntensity(1f, zone) | Map.SetLightsEnabled(true, zone), "reset (color, intensity, on)");
                break;

            default:
                Room current = ctx.Sender?.Room;
                ctx.Reply(
                    $"[LIGHTS] Supported here: room on/off={Map.SupportsRoomLights}, intensity={Map.SupportsLightIntensity}, color={Map.SupportsLightColor}\n" +
                    (current != null ? $"Your room: {current.Name} ({current.Zone}), has lights={current.HasLights}, enabled={current.LightsEnabled}, intensity={current.LightIntensity}\n" : string.Empty) +
                    "Usage: LIGHTS " + LightsUsage,
                    true);
                break;
        }
    }

    private static bool SetLights(Room room, bool enabled)
    {
        room.LightsEnabled = enabled;
        return Map.SupportsRoomLights;
    }

    private static void ApplyLights(CommandContext ctx, string target, Func<Room, bool> roomAction, Func<ZoneType, bool> zoneAction, string what)
    {
        target = string.IsNullOrEmpty(target) ? "all" : target.ToLowerInvariant();

        bool ok;
        string where;
        if (target == "here")
        {
            Room room = ctx.Sender?.Room;
            if (room == null)
            {
                ctx.Reply("[LIGHTS] Could not find your room (use it as a player, not from the server console).", false);
                return;
            }

            ok = roomAction(room);
            where = $"room {room.Name}";
        }
        else
        {
            ZoneType zone = target switch
            {
                "lcz" or "light" => ZoneType.LightContainment,
                "hcz" or "heavy" => ZoneType.HeavyContainment,
                "ez" or "entrance" => ZoneType.Entrance,
                "surface" or "sz" => ZoneType.Surface,
                _ => ZoneType.Unknown,
            };

            ok = zoneAction(zone);
            where = zone == ZoneType.Unknown ? "the whole facility" : zone.ToString();
        }

        ctx.Reply(ok ? $"[LIGHTS] Applied {what} to {where}." : $"[LIGHTS] {what} is not supported on this game version (see server console).", ok);
    }

    private static bool TryParseFloat(string text, out float value)
    {
        return float.TryParse(text?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }
}
