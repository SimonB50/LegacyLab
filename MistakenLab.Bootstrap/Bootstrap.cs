namespace MistakenLab.Bootstrap
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Runtime.CompilerServices;

    using MistakenLab.API.Loader;
    using MistakenLab.API.Loader.Plugin;

    /// <summary>
    /// The assembly loader class for MistakenLab.
    /// </summary>
    public sealed class Bootstrap
    {
        private const string ApiDllName = "MistakenLab.API.dll";
        private const string YamlDllName = "YamlDotNet.dll";
        private const string HarmonyDllName = "0Harmony.dll";

        /// <summary>
        /// Gets a value indicating whether MistakenLab has already been loaded or not.
        /// </summary>
        public static bool IsLoaded { get; private set; }

        public static void Load()
        {
            if (IsLoaded)
            {
                ServerConsole.AddLog("[MistakenLab.Bootstrap] MistakenLab has already been loaded!");
                return;
            }

            try
            {
                ServerConsole.AddLog("[MistakenLab.Bootstrap] MistakenLab is loading...");

                string rootPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MistakenLab");
                string globalPath = Path.Combine(rootPath, "global");
                string dependenciesPath = Path.Combine(globalPath, "dependencies");

                Directory.CreateDirectory(rootPath);
                Directory.CreateDirectory(globalPath);
                Directory.CreateDirectory(Path.Combine(globalPath, "plugins"));
                Directory.CreateDirectory(dependenciesPath);
                Directory.CreateDirectory(Path.Combine(globalPath, "configs"));

                string apiPath = Path.Combine(dependenciesPath, ApiDllName);
                string yamlPath = Path.Combine(dependenciesPath, YamlDllName);
                string harmonyPath = Path.Combine(dependenciesPath, HarmonyDllName);

                if (!File.Exists(apiPath))
                {
                    ServerConsole.AddLog($"[MistakenLab.Bootstrap] {ApiDllName} was not found, MistakenLab won't be loaded!");
                    return;
                }

                if (!File.Exists(yamlPath))
                {
                    ServerConsole.AddLog($"[MistakenLab.Bootstrap] {YamlDllName} was not found, MistakenLab won't be loaded!");
                    return;
                }

                if (!File.Exists(harmonyPath))
                {
                    ServerConsole.AddLog($"[MistakenLab.Bootstrap] {HarmonyDllName} was not found, MistakenLab won't be loaded!");
                    return;
                }

                Assembly[] preloaded =
                {
                    Assembly.Load(File.ReadAllBytes(yamlPath)),
                    Assembly.Load(File.ReadAllBytes(harmonyPath)),
                    Assembly.Load(File.ReadAllBytes(apiPath)),
                };

                AppDomain.CurrentDomain.AssemblyResolve += (_, args) =>
                {
                    string requested = new AssemblyName(args.Name).Name;
                    return preloaded.FirstOrDefault(a => a.GetName().Name == requested);
                };

                InitializeApi();

                IsLoaded = true;
            }
            catch (Exception exception)
            {
                ServerConsole.AddLog($"[MistakenLab.Bootstrap] MistakenLab loading error: {exception}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void InitializeApi()
        {
            PathManager.Initialize();
            PluginLoader.LoadAll();
            HarmonyManager.Initialize();
        }
    }
}
