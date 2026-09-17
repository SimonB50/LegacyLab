namespace MistakenLab.Loader
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Reflection;

    using MistakenLab.API.Features;
    using MistakenLab.API.Interfaces.Plugin;

    /// <summary>
    /// Used to handle plugins.
    /// </summary>
    public static class Loader
    {
        private const string DllSearchPattern = "*.dll";
        private const string PdbFileExtension = ".pdb";

        /// <summary>
        /// Whether the <see cref="PluginLoader"/> has been initialized.
        /// </summary>
        public static bool Initialized { get; private set; }

        /// <summary>
        /// The loaded <see cref="Assembly"/> dependencies.
        /// </summary>
        public static HashSet<Assembly> Dependencies { get; } = new();

        /// <summary>
        /// The loaded <see cref="Plugin"/>s.
        /// </summary>
        public static Dictionary<Plugin, Assembly> Plugins { get; } = new();

        /// <summary>
        /// The enabled <see cref="Plugin"/>s.
        /// </summary>
        public static HashSet<Plugin> EnabledPlugins { get; } = new();

        static Loader()
        {
            ConsoleLogger.Info($"Initializing at {Environment.CurrentDirectory}");

            Directory.CreateDirectory(Paths.Configs);
            Directory.CreateDirectory(Paths.Plugins);
            Directory.CreateDirectory(Paths.Dependencies);
        }

        /// <summary>
        /// Runs the plugin manager, by loading all dependencies, plugins, configs and then enables all plugins.
        /// </summary>
        /// <param name="dependencies">The dependencies that could have been loaded by MistakenLib.Bootstrap.</param>
        public static void Run(Assembly[] dependencies = null)
        {
            if (Initialized)
                return;

            ConsoleLogger.Info("Welcome to MistakenLab", "MistakenLab.Loader");
            ConsoleLogger.Info($"Game version: {GameInfo.GetVersion()}", "MistakenLab.Loader");

            Initialized = true;

            LoadDependencies(dependencies);
            LoadPlugins();
            EnablePlugins(Plugins.Keys.OrderBy(static plugin => plugin.Priority));
        }

        /// <summary>
        /// Loads dependencies from the predefined dependency path in <see cref="Paths.Dependencies"/>.
        /// </summary>
        /// <param name="dependencies">Dependencies that were already loaded.</param>
        private static void LoadDependencies(Assembly[] dependencies = null)
        {
            ConsoleLogger.Info("Loading all dependencies...", "MistakenLab.Loader");
            foreach (FileInfo file in new DirectoryInfo(Paths.Dependencies).GetFiles(DllSearchPattern, SearchOption.AllDirectories))
            {
                try
                {
                    if (dependencies != null && dependencies.Any(d => d.FullName == file.FullName))
                        continue;
                    Assembly assembly = Assembly.Load(File.ReadAllBytes(file.FullName));
                    Dependencies.Add(assembly);
                    ConsoleLogger.Info($"Successfully loaded {assembly.FullName}", "MistakenLab.Loader");
                }
                catch (Exception e)
                {
                    ConsoleLogger.Error($"Couldn't load the dependency inside '{file.FullName}'", "MistakenLab.Loader");
                    ConsoleLogger.Error(e.ToString());
                }
            }
        }

        /// <summary>
        /// Loads plugins from a collection of files.
        /// </summary>
        /// <param name="files">The collection of assemblies to load.</param>
        public static void LoadPlugins()
        {
            ConsoleLogger.Info("Loading all plugins...", "MistakenLab.Loader");
            Dictionary<string, Assembly> plugins = new();
            foreach (FileInfo file in new DirectoryInfo(Paths.Plugins).GetFiles(DllSearchPattern, SearchOption.AllDirectories))
            {
                try
                {
                    FileInfo pdb = new(Path.ChangeExtension(file.FullName, PdbFileExtension));
                    Assembly pluginAssembly = pdb.Exists
                        ? Assembly.Load(File.ReadAllBytes(file.FullName), File.ReadAllBytes(pdb.FullName))
                        : Assembly.Load(File.ReadAllBytes(file.FullName));
                    plugins.Add(file.FullName, pluginAssembly);
                }
                catch (Exception e)
                {
                    ConsoleLogger.Error($"Couldn't load the plugin inside '{file.FullName}'", "MistakenLab.Loader");
                    ConsoleLogger.Error(e.ToString());
                }
            }

            foreach (KeyValuePair<string, Assembly> plugin in plugins)
            {
                try
                {
                    InstantiatePlugins(plugin.Value.GetTypes(), plugin.Value, plugin.Key);
                }
                catch (Exception e)
                {
                    ConsoleLogger.Error($"Couldn't load the plugin inside '{plugin.Key}'", "MistakenLab.Loader");
                    ConsoleLogger.Error(e.ToString());
                }
            }
        }

        private static void InstantiatePlugins(Type[] types, Assembly assembly, string filePath)
        {
            foreach (Type type in types)
            {
                if (!type.IsSubclassOf(typeof(Plugin)) || type.IsAbstract)
                    continue;

                if (Activator.CreateInstance(type) is not Plugin plugin)
                    continue;

                plugin.FilePath = filePath;

                Plugins.Add(plugin, assembly);
                ConsoleLogger.Info($"Successfully loaded {plugin.Name}", "MistakenLab.Loader");
            }
        }

        /// <summary>
        /// Enables a collection of <see cref="Plugin"/>s.
        /// </summary>
        /// <param name="plugins">The sorted collection of <see cref="Plugin"/>s.</param>
        public static void EnablePlugins(IEnumerable<Plugin> plugins)
        {
            foreach (Plugin plugin in plugins)
            {
                if (!plugin.TryLoadProperties())
                    continue;

                if (plugin.Properties?.IsEnabled == false)
                    continue;

                // We check if the required version is compatible with the installed LabAPI version
                if (!ValidateVersion(plugin))
                    continue;

                // We finally enable the plugin
                EnablePlugin(plugin);
            }
        }

        /// <summary>
        /// Enables a <see cref="Plugin"/>.
        /// </summary>
        /// <param name="plugin">The <see cref="Plugin"/> to enable.</param>
        public static void EnablePlugin(Plugin plugin)
        {
            try
            {
                // We load the configurations of the plugin
                plugin.LoadConfigs();

                // We register all the plugin commands
                // plugin.RegisterCommands();

                // We enable the plugin if it is not disabled
                plugin.Enable();

                // We add the plugin to the enabled plugins list
                EnabledPlugins.Add(plugin);

                // We finally log that the plugin has been enabled
                ConsoleLogger.Info($"Successfully enabled {plugin}", "MistakenLab.Loader");
            }
            catch (Exception e)
            {
                ConsoleLogger.Error($"Couldn't enable the plugin {plugin}", "MistakenLab.Loader");
                ConsoleLogger.Error(e.ToString());
            }
        }
    }
}
