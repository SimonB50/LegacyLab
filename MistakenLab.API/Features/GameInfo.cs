namespace MistakenLab.API.Features
{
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
#if SERVER_IS_5 || SERVER_IS_6
            return UnityEngine.Object.FindObjectOfType<CustomNetworkManager>().CompatibleVersions[0];
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            return CustomNetworkManager.CompatibleVersions[0];
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_13
            return GameCore.Version.VersionString;
#endif
        }
    }
}
