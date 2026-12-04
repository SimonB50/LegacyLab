namespace LegacyLab.API.Features;

/// <summary>
/// Utilities for interacting with game version.
/// </summary>
/// <remarks>Kept for compatibility; <see cref="GameVersion"/> has the same information and more.</remarks>
public static class GameInfo
{
    /// <summary>
    /// Get server's current version.
    /// </summary>
    /// <returns>Version of the server, the same as <see cref="GameVersion.Full"/>.</returns>
    public static string GetVersion() => GameVersion.Full;
}
