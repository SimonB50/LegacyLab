using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

using LegacyLab.API.Loader;
using LegacyLab.API.Loader.Plugin;

namespace LegacyLab.Bootstrap;

/// <summary>
/// Entry point injected into <c>Assembly-CSharp.dll</c> by LegacyLab.Patcher and called from <c>ServerConsole.Start</c>.
/// Loads the core dependencies from <c>%AppData%/LegacyLab/global/dependencies</c> and starts the plugin loader.
/// </summary>
/// <remarks>
/// This type is moved into the game assembly, so it must not touch any LegacyLab.API type before
/// <see cref="Load"/> has loaded that assembly - API calls live in <see cref="InitializeApi"/>, which is never inlined.
/// </remarks>
public static class Bootstrap
{
    private const string LogPrefix = "[LegacyLab.Bootstrap]";
    private const string RootDirectoryName = "LegacyLab";
    private const string LegacyRootDirectoryName = "MistakenLab";

    private static readonly string[] CoreDependencies = { "YamlDotNet.dll", "0Harmony.dll", "LegacyLab.API.dll" };

    /// <summary>
    /// Gets a value indicating whether LegacyLab has already been loaded.
    /// </summary>
    public static bool IsLoaded { get; private set; }

    /// <summary>
    /// Loads LegacyLab. Subsequent calls are ignored.
    /// </summary>
    public static void Load()
    {
        if (IsLoaded)
        {
            Log("LegacyLab has already been loaded!");
            return;
        }

        try
        {
            Log("LegacyLab is loading...");

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string rootPath = Path.Combine(appData, RootDirectoryName);

            MigrateLegacyRoot(Path.Combine(appData, LegacyRootDirectoryName), rootPath);

            string dependenciesPath = Path.Combine(Path.Combine(rootPath, "global"), "dependencies");
            Directory.CreateDirectory(dependenciesPath);

            string[] paths = CoreDependencies.Select(name => Path.Combine(dependenciesPath, name)).ToArray();
            if (!paths.All(File.Exists))
            {
                Log($"Load aborted - missing core dependencies in {dependenciesPath}:");
                foreach (string path in paths)
                    Log($"  - {Path.GetFileName(path)}: {(File.Exists(path) ? "Found" : "MISSING")}");

                return;
            }

            Assembly[] preloaded = paths.Select(LoadAssembly).ToArray();

            AppDomain.CurrentDomain.AssemblyResolve += (_, args) =>
            {
                string requested = new AssemblyName(args.Name).Name;
                return preloaded.FirstOrDefault(assembly => assembly.GetName().Name == requested);
            };

            InitializeApi();

            IsLoaded = true;
        }
        catch (Exception exception)
        {
            Log($"LegacyLab loading error: {exception}");
        }
    }

    /// <summary>
    /// Moves an existing pre-rebrand <c>MistakenLab</c> directory to the new location, keeping configs and plugins.
    /// </summary>
    private static void MigrateLegacyRoot(string legacyRoot, string root)
    {
        if (!Directory.Exists(legacyRoot) || Directory.Exists(root))
            return;

        try
        {
            Directory.Move(legacyRoot, root);
            Log($"Migrated {legacyRoot} -> {root}.");
            Log("Plugins and dependencies built against MistakenLab.API must be rebuilt against LegacyLab.API.");
        }
        catch (Exception exception)
        {
            Log($"Could not migrate {legacyRoot} to {root}, continuing with a fresh directory: {exception.Message}");
        }
    }

    private static Assembly LoadAssembly(string path)
    {
        string symbols = Path.ChangeExtension(path, ".pdb");

        return File.Exists(symbols)
            ? Assembly.Load(File.ReadAllBytes(path), File.ReadAllBytes(symbols))
            : Assembly.Load(File.ReadAllBytes(path));
    }

    private static void Log(string message) => ServerConsole.AddLog($"{LogPrefix} {message}");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void InitializeApi()
    {
        PathManager.Initialize();
        HarmonyManager.Initialize();
        PluginLoader.LoadAll();
    }
}
