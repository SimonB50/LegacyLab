namespace MistakenLab.Loader.Utils
{
    /// <summary>
    /// Utilities for interacting with game version.
    /// </summary>
    public static class Version
    {
        /// <summary>
        /// Get server's current version.
        /// </summary>
        /// <returns>Version of the server.</returns>
        public static string Get()
        {
#if SERVER_IS_5
            return UnityEngine.Object.FindObjectOfType<CustomNetworkManager>().CompatibleVersions[0];
#elif SERVER_IS_13
            return GameCore.Version.VersionString;
#endif
        }
    }
}
