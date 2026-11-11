using System;
using System.Collections.Generic;
using System.Linq;

using LegacyLab.API.Enums;

using UnityEngine;

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// Facility-wide light control; see <see cref="Room"/> for what each version supports. <c>zone</c> =
/// <see cref="ZoneType.Unknown"/> means the whole facility.
/// </summary>
public static partial class Map
{
    private static readonly HashSet<string> WarnedFeatures = new();

    /// <summary>
    /// Gets whether rooms can be turned on/off individually (v10+).
    /// </summary>
    public static bool SupportsRoomLights
    {
        get
        {
#if SERVER_GE_10
            return true;
#else
            return false;
#endif
        }
    }

    /// <summary>
    /// Gets whether the light intensity can be changed (v10-v12).
    /// </summary>
    public static bool SupportsLightIntensity
    {
        get
        {
#if SERVER_GE_10 && SERVER_LE_12
            return true;
#else
            return false;
#endif
        }
    }

    /// <summary>
    /// Gets whether the light color can be changed (v11+).
    /// </summary>
    public static bool SupportsLightColor
    {
        get
        {
#if SERVER_GE_11
            return true;
#else
            return false;
#endif
        }
    }

    /// <summary>
    /// Turns the lights off for the given time.
    /// </summary>
    /// <remarks>
    /// v5-v7: not supported. v8: Heavy Containment only (whole facility = HCZ), in 10 second steps (the game's fixed
    /// overcharge), so the time is rounded up to 10 s. v9: Heavy Containment or the whole facility. v10+: any zone.
    /// </remarks>
    /// <returns>Whether the version supports the request.</returns>
    public static bool Blackout(float seconds, ZoneType zone = ZoneType.Unknown)
    {
#if SERVER_IS_8
        if (zone != ZoneType.Unknown && zone != ZoneType.HeavyContainment)
            return Unsupported("Map.Blackout outside Heavy Containment", "v9+ (facility) / v10+ (any zone)");

        if (Generator079.mainGenerator == null || seconds <= 0f)
            return false;

        int steps = Mathf.CeilToInt(seconds / 10f);
        for (int i = 0; i < steps; i++)
        {
            Timing.CallDelayed(i * 10f, () =>
            {
                if (Generator079.mainGenerator != null)
                    Generator079.mainGenerator.CallRpcOvercharge();
            });
        }

        return true;
#elif SERVER_IS_9
        if (zone != ZoneType.Unknown && zone != ZoneType.HeavyContainment)
            return Unsupported("Map.Blackout of a single zone other than Heavy Containment", "v10+");

        if (Generator079.mainGenerator == null)
            return false;

        Generator079.mainGenerator.RpcCustomOverchargeForOurBeautifulModCreators(seconds, zone == ZoneType.HeavyContainment);
        return true;
#elif SERVER_GE_10
        foreach (Room room in RoomsIn(zone))
            room.Blackout(seconds);

        return true;
#else
        return Unsupported("Map.Blackout", "v8+");
#endif
    }

    /// <summary>
    /// Turns the lights on or off until changed again. Available on v10+.
    /// </summary>
    /// <returns>Whether the version supports it.</returns>
    public static bool SetLightsEnabled(bool enabled, ZoneType zone = ZoneType.Unknown)
    {
#if SERVER_GE_10
        foreach (Room room in RoomsIn(zone))
            room.LightsEnabled = enabled;

        return true;
#else
        return Unsupported("Map.SetLightsEnabled", "v10+");
#endif
    }

    /// <summary>
    /// Sets the light intensity multiplier (1 = normal). Available on v10-v12.
    /// </summary>
    /// <returns>Whether the version supports it.</returns>
    public static bool SetLightIntensity(float multiplier, ZoneType zone = ZoneType.Unknown)
    {
        if (!SupportsLightIntensity)
            return Unsupported("Map.SetLightIntensity", "v10-v12");

        foreach (Room room in RoomsIn(zone))
            room.SetLightIntensity(multiplier);

        return true;
    }

    /// <summary>
    /// Overrides the light color (components 0-1). Available on v11+.
    /// </summary>
    /// <returns>Whether the version supports it.</returns>
    public static bool SetLightColor(float r, float g, float b, ZoneType zone = ZoneType.Unknown)
    {
        if (!SupportsLightColor)
            return Unsupported("Map.SetLightColor", "v11+");

        foreach (Room room in RoomsIn(zone))
            room.SetLightColor(r, g, b);

        return true;
    }

    /// <summary>
    /// Overrides the light color with an HTML color ("#FF8000", "red", ...). Available on v11+.
    /// </summary>
    /// <returns>Whether the color is valid and the version supports it.</returns>
    public static bool SetLightColor(string htmlColor, ZoneType zone = ZoneType.Unknown)
    {
        return TryParseColor(htmlColor, out Color color) && SetLightColor(color.r, color.g, color.b, zone);
    }

    /// <summary>
    /// Restores the original light color. Available on v11+.
    /// </summary>
    /// <returns>Whether the version supports it.</returns>
    public static bool ResetLightColor(ZoneType zone = ZoneType.Unknown)
    {
        if (!SupportsLightColor)
            return Unsupported("Map.ResetLightColor", "v11+");

        foreach (Room room in RoomsIn(zone))
            room.ResetLightColor();

        return true;
    }

    private static IEnumerable<Room> RoomsIn(ZoneType zone)
    {
        return Room.List.Where(room => room != null && (zone == ZoneType.Unknown || room.Zone == zone)).ToList();
    }

    internal static bool TryParseColor(string htmlColor, out Color color)
    {
        color = Color.white;
        if (string.IsNullOrEmpty(htmlColor))
            return false;

        string value = htmlColor.Trim();
        if (!value.StartsWith("#") && value.Length is 6 or 8 && value.All(Uri.IsHexDigit))
            value = "#" + value;

        return ColorUtility.TryParseHtmlString(value, out color);
    }

    /// <summary>
    /// Logs (once per feature) that the running game version cannot do something.
    /// </summary>
    /// <returns>Always <see langword="false"/>.</returns>
    internal static bool Unsupported(string feature, string versions)
    {
        if (WarnedFeatures.Add(feature))
            ConsoleLogger.Warn($"[LegacyLab] {feature} is not supported on this game version (needs {versions}).");

        return false;
    }
}
