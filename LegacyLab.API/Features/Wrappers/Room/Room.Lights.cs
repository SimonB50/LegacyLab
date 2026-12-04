using System.Collections.Generic;
using System.Linq;

using LegacyLab.API.Enums;

using UnityEngine;

#if SERVER_IS_10
using System;

using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Player;
#endif

#if SERVER_IS_13
using LightController = global::RoomLightController;
#elif SERVER_GE_10
using LightController = global::FlickerableLightController;
#endif

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// Room light control. What the game can network differs per version:
/// <list type="bullet">
/// <item>v5-v9: no per-room control (v8-v9 only have a facility / HCZ blackout, see <see cref="Map.Blackout"/>).</item>
/// <item>v10: on/off (flicker) and intensity; no color.</item>
/// <item>v11-v12: on/off, intensity and color.</item>
/// <item>v13: on/off and color; the game removed the intensity multiplier.</item>
/// </list>
/// Unsupported calls do nothing, return <see langword="false"/> and log a warning once.
/// </summary>
public partial class Room
{
    /// <summary>
    /// Long enough to count as "until turned back on" for v10, which only knows timed flickering.
    /// </summary>
    private const float PermanentBlackout = 1000000f;

#if SERVER_GE_10
    private List<LightController> _lightControllers;

    internal List<LightController> LightControllers
    {
        get
        {
            if (_lightControllers == null || _lightControllers.Any(controller => controller == null))
                _lightControllers = FindLightControllers();

            return _lightControllers;
        }
    }

    private List<LightController> FindLightControllers()
    {
        List<LightController> controllers = new();
#if SERVER_GE_12
        foreach (LightController controller in LightController.Instances)
        {
            if (controller != null && controller.Room == Base)
                controllers.Add(controller);
        }
#else
        if (GameObject != null)
            controllers.AddRange(GameObject.GetComponentsInChildren<LightController>());

        if (controllers.Count == 0)
        {
            foreach (LightController controller in UnityEngine.Object.FindObjectsOfType<LightController>())
            {
                if (controller != null && GetByPosition(controller.transform.position) == this)
                    controllers.Add(controller);
            }
        }
#endif
        return controllers;
    }
#endif

    /// <summary>
    /// Gets whether the room has controllable lights (always <see langword="false"/> before v10).
    /// </summary>
    public bool HasLights
    {
        get
        {
#if SERVER_GE_10
            return LightControllers.Count > 0;
#else
            return false;
#endif
        }
    }

    /// <summary>
    /// Gets or sets whether the room's lights are on. Turning them off lasts until they are turned back on (v10:
    /// a very long flicker, so players joining later still see them on). Available on v10+.
    /// </summary>
    public bool LightsEnabled
    {
        get
        {
#if SERVER_IS_10
            return LightControllers.All(controller => controller.IsEnabled());
#elif SERVER_GE_11
            return LightControllers.All(controller => controller.NetworkLightsEnabled);
#else
            return true;
#endif
        }

        set
        {
#if SERVER_IS_10
            foreach (LightController controller in LightControllers)
                controller.ServerFlickerLights(value ? 0f : PermanentBlackout);
#elif SERVER_GE_11
            foreach (LightController controller in LightControllers)
            {
                controller._flickerDuration = 0f;
                controller.NetworkLightsEnabled = value;
            }
#else
            VersionSupport.Report(GameFeature.RoomLights, "Room.LightsEnabled");
#endif
        }
    }

    /// <summary>
    /// Turns the room's lights off for the given time. Available on v10+ (v8-v9: <see cref="Map.Blackout"/>).
    /// </summary>
    /// <returns>Whether the version supports it.</returns>
    public bool Blackout(float seconds)
    {
#if SERVER_GE_10
        foreach (LightController controller in LightControllers)
            controller.ServerFlickerLights(seconds);

        return true;
#else
        return VersionSupport.Report(GameFeature.RoomLights, "Room.Blackout");
#endif
    }

    /// <summary>
    /// Gets or sets the light intensity multiplier (1 = normal, 0 = dark, above 1 = brighter). Available on v10-v12;
    /// other versions return 1 and ignore the setter.
    /// </summary>
    public float LightIntensity
    {
        get
        {
#if SERVER_IS_10
            LightController controller = LightControllers.FirstOrDefault();
            return controller != null ? RoomLightIntensityCache.Get(controller) : 1f;
#elif SERVER_GE_11 && SERVER_LE_12
            LightController controller = LightControllers.FirstOrDefault();
            return controller != null ? controller.LightIntensityMultiplier : 1f;
#else
            return 1f;
#endif
        }

        set
        {
            SetLightIntensity(value);
        }
    }

    /// <summary>
    /// Sets the light intensity multiplier (1 = normal). Available on v10-v12.
    /// </summary>
    /// <returns>Whether the version supports it.</returns>
    public bool SetLightIntensity(float multiplier)
    {
#if SERVER_IS_10
        foreach (LightController controller in LightControllers)
            RoomLightIntensityCache.Set(controller, multiplier);

        return true;
#elif SERVER_GE_11 && SERVER_LE_12
        foreach (LightController controller in LightControllers)
            controller.LightIntensityMultiplier = multiplier;

        return true;
#else
        return VersionSupport.Report(GameFeature.LightIntensity, "Room.LightIntensity");
#endif
    }

    /// <summary>
    /// Overrides the color of the room's lights. Components are 0-1 (1, 1, 1 = white). Available on v11+.
    /// </summary>
    /// <remarks>
    /// v11-v12 use the warhead light override, so the warhead turning its lights on/off can replace the color.
    /// </remarks>
    /// <returns>Whether the version supports it.</returns>
    public bool SetLightColor(float r, float g, float b)
    {
#if SERVER_GE_11 && SERVER_LE_12
        foreach (LightController controller in LightControllers)
        {
            controller.WarheadLightColor = new Color(r, g, b, 1f);
            controller.WarheadLightOverride = true;
        }

        return true;
#elif SERVER_IS_13
        foreach (LightController controller in LightControllers)
            controller.NetworkOverrideColor = new Color(r, g, b, 1f);

        return true;
#else
        return VersionSupport.Report(GameFeature.LightColor, "Room.SetLightColor");
#endif
    }

    /// <summary>
    /// Overrides the color of the room's lights with an HTML color ("#FF8000", "red", ...). Available on v11+.
    /// </summary>
    /// <returns>Whether the color is valid and the version supports it.</returns>
    public bool SetLightColor(string htmlColor)
    {
        return Map.TryParseColor(htmlColor, out Color color) && SetLightColor(color.r, color.g, color.b);
    }

    /// <summary>
    /// Restores the room's original light color. Available on v11+.
    /// </summary>
    /// <returns>Whether the version supports it.</returns>
    public bool ResetLightColor()
    {
#if SERVER_GE_11 && SERVER_LE_12
        foreach (LightController controller in LightControllers)
        {
            controller.WarheadLightOverride = false;
            controller.WarheadLightColor = LightController.DefaultWarheadColor;
        }

        return true;
#elif SERVER_IS_13
        foreach (LightController controller in LightControllers)
            controller.NetworkOverrideColor = Color.clear;

        return true;
#else
        return VersionSupport.Report(GameFeature.LightColor, "Room.ResetLightColor");
#endif
    }
}

#if SERVER_IS_10
/// <summary>
/// v10 sends the intensity as a one-off RPC (no SyncVar): remember the values and resend them to players who join later.
/// </summary>
internal static class RoomLightIntensityCache
{
    private static readonly Dictionary<FlickerableLightController, float> Values = new();
    private static bool _subscribed;

    internal static float Get(FlickerableLightController controller) => Values.TryGetValue(controller, out float value) ? value : 1f;

    internal static void Set(FlickerableLightController controller, float value)
    {
        if (!_subscribed)
        {
            _subscribed = true;
            PlayerEvents.PlayerJoined += OnPlayerJoined;
            ServerEvents.WaitingForPlayers += Values.Clear;
        }

        if (Math.Abs(value - 1f) < 0.0001f)
            Values.Remove(controller);
        else
            Values[controller] = value;

        controller.ServerSetLightIntensity(value);
    }

    private static void OnPlayerJoined(PlayerJoinedEventArgs ev)
    {
        if (Values.Count == 0)
            return;

        // Give the client a moment to finish loading the map before the RPC arrives.
        Timing.CallDelayed(2f, () =>
        {
            foreach (KeyValuePair<FlickerableLightController, float> pair in Values.ToList())
            {
                if (pair.Key != null)
                    pair.Key.ServerSetLightIntensity(pair.Value);
            }
        });
    }
}
#endif
