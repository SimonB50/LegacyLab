namespace LegacyLab.API.Features;

/// <summary>
/// Utilities for interacting with game version.
/// </summary>
public static class GameInfo
{
    /// <summary>
    /// Get server's current version.
    /// </summary>
    /// <returns>Version of the server.</returns>
    public static string GetVersion()
    {
#if SERVER_LE_6
        return UnityEngine.Object.FindObjectOfType<CustomNetworkManager>().CompatibleVersions[0];
#elif SERVER_GE_7 && SERVER_LE_9
        return CustomNetworkManager.CompatibleVersions[0];
#elif SERVER_GE_10
        return GameCore.Version.VersionString;
#endif
    }
}
