namespace LegacyLab.API.Features;

/// <summary>
/// The SCP: Secret Laboratory major version this build of LegacyLab targets, with helpers to compare against it.
/// </summary>
/// <remarks>
/// Every LegacyLab build is compiled for exactly one major version (<c>LegacyLab.API.v{N}</c>), so <see cref="Major"/>
/// is fixed for the lifetime of the server. Use it for runtime checks in plugins that are themselves built once for
/// several versions; plugins built per version can use the <c>SERVER_IS_N</c> / <c>SERVER_GE_N</c> /
/// <c>SERVER_LE_N</c> preprocessor symbols instead. See <see cref="VersionSupport"/> for what each version supports.
/// </remarks>
public static class GameVersion
{
#if SERVER_IS_5
    private const int Compiled = 5;
#elif SERVER_IS_6
    private const int Compiled = 6;
#elif SERVER_IS_7
    private const int Compiled = 7;
#elif SERVER_IS_8
    private const int Compiled = 8;
#elif SERVER_IS_9
    private const int Compiled = 9;
#elif SERVER_IS_10
    private const int Compiled = 10;
#elif SERVER_IS_11
    private const int Compiled = 11;
#elif SERVER_IS_12
    private const int Compiled = 12;
#elif SERVER_IS_13
    private const int Compiled = 13;
#elif SERVER_IS_14
    private const int Compiled = 14;
#else
#error Unknown game version: set MajorVersion (5-14).
#endif

    /// <summary>
    /// Gets the major game version this build targets (5-14).
    /// </summary>
    public static int Major => Compiled;

    /// <summary>
    /// Gets the oldest major game version LegacyLab supports.
    /// </summary>
    public static int Oldest => 5;

    /// <summary>
    /// Gets the newest major game version LegacyLab supports.
    /// </summary>
    public static int Newest => 14;

    /// <summary>
    /// Gets the full version string reported by the running game, e.g. <c>13.5.1</c>.
    /// </summary>
    public static string Full
    {
        get
        {
#if SERVER_LE_6
            return UnityEngine.Object.FindObjectOfType<CustomNetworkManager>().CompatibleVersions[0];
#elif SERVER_GE_7 && SERVER_LE_9
            return CustomNetworkManager.CompatibleVersions[0];
#else
            return GameCore.Version.VersionString;
#endif
        }
    }

    /// <summary>
    /// Gets whether the running game is exactly major version <paramref name="major"/>.
    /// </summary>
    /// <param name="major">The major version.</param>
    /// <returns><see langword="true"/> when <see cref="Major"/> equals <paramref name="major"/>.</returns>
    public static bool Is(int major) => Major == major;

    /// <summary>
    /// Gets whether the running game is major version <paramref name="major"/> or newer.
    /// </summary>
    /// <param name="major">The oldest accepted major version.</param>
    /// <returns><see langword="true"/> when <see cref="Major"/> is at least <paramref name="major"/>.</returns>
    public static bool IsAtLeast(int major) => Major >= major;

    /// <summary>
    /// Gets whether the running game is major version <paramref name="major"/> or older.
    /// </summary>
    /// <param name="major">The newest accepted major version.</param>
    /// <returns><see langword="true"/> when <see cref="Major"/> is at most <paramref name="major"/>.</returns>
    public static bool IsAtMost(int major) => Major <= major;

    /// <summary>
    /// Gets whether the running game's major version lies between <paramref name="min"/> and <paramref name="max"/>
    /// (both inclusive).
    /// </summary>
    /// <param name="min">The oldest accepted major version.</param>
    /// <param name="max">The newest accepted major version.</param>
    /// <returns><see langword="true"/> when <see cref="Major"/> is in the range.</returns>
    public static bool IsBetween(int min, int max) => Major >= min && Major <= max;
}
