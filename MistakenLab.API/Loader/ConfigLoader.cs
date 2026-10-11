using System;
using System.IO;

using MistakenLab.API.Features;
using MistakenLab.API.Loader.Plugin;

using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace MistakenLab.API.Loader;

public static class ConfigLoader
{
    private static readonly ISerializer Serializer = new SerializerBuilder()
        .WithNamingConvention(UnderscoredNamingConvention.Instance)
        .Build();

    private static readonly IDeserializer Deserializer = new DeserializerBuilder()
        .WithNamingConvention(UnderscoredNamingConvention.Instance)
        .IgnoreUnmatchedProperties()
        .Build();

    public static void LoadConfig<TConfig>(Plugin<TConfig> plugin) where TConfig : class, new()
    {
        FileInfo globalConfig = new(Path.Combine(PathManager.GlobalConfigs.FullName, plugin.ConfigName));

        FileInfo target = globalConfig;

        try
        {
            if (!target.Exists)
            {
                plugin.Config = new TConfig();
                Save(plugin.Config, target.FullName);
                ConsoleLogger.Info($"[Config] Generated default config for '{plugin.Name}' at {target.FullName}");
                return;
            }

            string content = File.ReadAllText(target.FullName);
            plugin.Config = Deserializer.Deserialize<TConfig>(content) ?? new TConfig();

            Save(plugin.Config, target.FullName);

            ConsoleLogger.Info($"[Config] Loaded config for '{plugin.Name}' from {target.FullName}");
        }
        catch (Exception e)
        {
            plugin.Config = new TConfig();
            ConsoleLogger.Error($"[Config] Failed to load config for '{plugin.Name}', using defaults: {e}");
        }
    }

    private static void Save<TConfig>(TConfig config, string path) where TConfig : class
    {
        try
        {
            string dir = Path.GetDirectoryName(path);
            if(!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(path, Serializer.Serialize(config));
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[Config] Failed to save config to '{path}': {e}");
        }
    }
}
