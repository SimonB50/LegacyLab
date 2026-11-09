using System;
using System.Collections.Generic;
using System.IO;

using LegacyLab.API.Features;
using LegacyLab.API.Loader.Plugin;

namespace LegacyLab.API.Loader;

/// <summary>
/// Loads and saves plugin configs (<c>global/configs/{ConfigName}</c>) with LegacyLab's <see cref="Yaml"/> serializer.
/// </summary>
public static class ConfigLoader
{
    /// <summary>
    /// Loads the config of <paramref name="plugin"/>. A missing file is created with the defaults; an existing file is
    /// rewritten after loading (adding new options and their descriptions) only if its content changed. If the file
    /// cannot be parsed, the defaults are used and the file is left untouched.
    /// </summary>
    /// <typeparam name="TConfig">The config type.</typeparam>
    /// <param name="plugin">The plugin.</param>
    public static void LoadConfig<TConfig>(Plugin<TConfig> plugin)
        where TConfig : class, new()
    {
        string path = Path.Combine(PathManager.GlobalConfigs.FullName, plugin.ConfigName);

        TConfig config = new();
        string original = null;

        try
        {
            if (File.Exists(path))
            {
                original = File.ReadAllText(path);

                List<string> warnings = new();
                Yaml.Populate(original, config, warnings);
                foreach (string warning in warnings)
                    ConsoleLogger.Warn($"[Config] {plugin.Name}: {warning}");
            }
        }
        catch (Exception e)
        {
            plugin.Config = new TConfig();
            ConsoleLogger.Error($"[Config] Failed to load the config of '{plugin.Name}' ({path}), using defaults; the file was not changed: {e.Message}");
            return;
        }

        plugin.Config = config;
        Save(config, path, original);

        ConsoleLogger.Info(original == null
            ? $"[Config] Generated default config for '{plugin.Name}' at {path}"
            : $"[Config] Loaded config for '{plugin.Name}'");
    }

    /// <summary>
    /// Writes <paramref name="config"/> to <paramref name="path"/> unless the file already has that content.
    /// </summary>
    private static void Save(object config, string path, string current)
    {
        try
        {
            string yaml = Yaml.Serialize(config);
            if (yaml == current)
                return;

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllText(path, yaml);
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[Config] Failed to save config to '{path}': {e}");
        }
    }
}
