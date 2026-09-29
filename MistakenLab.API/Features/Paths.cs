//namespace MistakenLab.API.Features
//{
//    using System;
//    using System.IO;

//    /// <summary>
//    /// A set of useful paths.
//    /// </summary>
//    public static class Paths
//    {
//        static Paths() => Reload();

//        /// <summary>
//        /// Gets AppData path.
//        /// </summary>
//        public static string AppData { get; } = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

//        /// <summary>
//        /// Gets managed assemblies directory path.
//        /// </summary>
//        public static string ManagedAssemblies { get; } = Path.Combine(Path.Combine(Environment.CurrentDirectory, "SCPSL_Data"), "Managed");

//        /// <summary>
//        /// Gets or sets MistakenLab directory path.
//        /// </summary>
//        public static string MistakenLab { get; set; }

//        /// <summary>
//        /// Gets or sets plugins path.
//        /// </summary>
//        public static string Plugins { get; set; }

//        /// <summary>
//        /// Gets or sets Dependencies directory path.
//        /// </summary>
//        public static string Dependencies { get; set; }

//        /// <summary>
//        /// Gets or sets the configuration folder path.
//        /// </summary>
//        public static string Configs { get; set; }

//        /// <summary>
//        /// Gets or sets the loader configuration file path.
//        /// </summary>
//        public static string LoaderConfig { get; set; }

//        /// <summary>
//        /// Gets or sets individual configs directory path.
//        /// </summary>
//        public static string PluginConfigs { get; set; }

//        /// <summary>
//        /// Gets or sets individual translations directory path.
//        /// </summary>
//        public static string PluginTranslations { get; set; }

//        /// <summary>
//        /// Reloads all paths.
//        /// </summary>
//        /// <param name="rootDirectoryName">The new root directory name.</param>
//        public static void Reload(string rootDirectoryName = "MistakenLab")
//        {
//            MistakenLab = Path.Combine(AppData, rootDirectoryName);
//            Configs = Path.Combine(MistakenLab, "Configs");
//            LoaderConfig = Path.Combine(Configs, "loader.yml");
//            Plugins = Path.Combine(MistakenLab, "Plugins");
//            Dependencies = Path.Combine(Plugins, "dependencies");
//            PluginConfigs = Path.Combine(Configs, "Plugins");
//            PluginTranslations = Path.Combine(Configs, "Translations");
//        }

//        /// <summary>
//        /// Gets the config path of a plugin.
//        /// </summary>
//        /// <param name="pluginPrefix">The prefix of the plugin.</param>
//        /// <param name="configName">The name of the configuration file.</param>
//        /// <returns>The config path of the plugin.</returns>
//        public static string GetConfigPath(string pluginPrefix, string configName) => Path.Combine(Path.Combine(PluginConfigs, pluginPrefix), $"{configName}.yml");

//        /// <summary>
//        /// Gets the translation path of a plugin.
//        /// </summary>
//        /// <param name="pluginPrefix">The prefix of the plugin.</param>
//        /// <param name="translationName">The name of the translation file.</param>
//        /// <returns>The translation path of the plugin.</returns>
//        public static string GetTranslationPath(string pluginPrefix, string translationName) => Path.Combine(Path.Combine(PluginTranslations, pluginPrefix), $"{translationName}.yml");
//    }
//}
