using System.Collections.Generic;

namespace LegacyLab.API.Features;

/// <summary>
/// Shared handling of features the running game version does not have.
/// </summary>
internal static class VersionSupport
{
    private static readonly HashSet<string> WarnedFeatures = new();

    /// <summary>
    /// Logs (once per feature) that the running game version cannot do something.
    /// </summary>
    /// <param name="feature">What was attempted, e.g. <c>Player.ArtificialHealth</c>.</param>
    /// <param name="versions">The game versions that support it, e.g. <c>v9+</c>.</param>
    /// <returns>Always <see langword="false"/>, so callers can <c>return VersionSupport.Unsupported(...)</c>.</returns>
    internal static bool Unsupported(string feature, string versions)
    {
        bool first;
        lock (WarnedFeatures)
            first = WarnedFeatures.Add(feature);

        if (first)
            ConsoleLogger.Warn($"[LegacyLab] {feature} is not supported on this game version (needs {versions}).");

        return false;
    }
}
