using System;
using System.Collections.Generic;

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
    /// Gets the patch classes that failed to apply.
    /// </summary>
    public static List<Type> FailedPatches { get; } = new();

    /// <summary>
    /// Applies all patches declared in this assembly. Subsequent calls are ignored.
    /// </summary>
    /// <remarks>
    /// Patch classes are applied one by one: <see cref="Harmony.PatchAll()"/> stops at the first failing class, which
    /// would silently leave every following patch (events, hints, commands, ...) unapplied.
    /// </remarks>
    public static void Initialize()
    {
        if (Instance != null)
            return;

        Instance = new Harmony(HarmonyId);

        int applied = 0;
        foreach (Type type in AccessTools.GetTypesFromAssembly(typeof(HarmonyManager).Assembly))
        {
            try
            {
                List<System.Reflection.MethodInfo> patched = Instance.CreateClassProcessor(type).Patch();
                if (patched != null && patched.Count > 0)
                    applied++;
            }
            catch (Exception e)
            {
                FailedPatches.Add(type);
                ConsoleLogger.Error($"Failed to apply Harmony patch {type.FullName}: {e.InnerException?.Message ?? e.Message}");
            }
        }

        if (FailedPatches.Count > 0)
            ConsoleLogger.Warn($"Applied {applied} Harmony patch class(es); {FailedPatches.Count} failed - the related features will not work.");
        else
            ConsoleLogger.Info($"Applied {applied} Harmony patch class(es).");
    }
}
