using System;

using HarmonyLib;

using LegacyLab.API.Features;

namespace LegacyLab.API.Loader;

/// <summary>
/// Applies every LegacyLab.API Harmony patch.
/// </summary>
public static class HarmonyManager
{
    /// <summary>
    /// The Harmony ID used for LegacyLab.API patches.
    /// </summary>
    public const string HarmonyId = "legacylab.api";

    /// <summary>
    /// Gets the Harmony instance that owns LegacyLab.API patches, or <see langword="null"/> before <see cref="Initialize"/>.
    /// </summary>
    public static Harmony Instance { get; private set; }

    /// <summary>
    /// Applies all patches declared in this assembly. Subsequent calls are ignored.
    /// </summary>
    public static void Initialize()
    {
        if (Instance != null)
            return;

        try
        {
            Instance = new Harmony(HarmonyId);
            Instance.PatchAll(typeof(HarmonyManager).Assembly);
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"Failed to apply Harmony patches: {e}");
        }
    }
}
