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
        FileInfo portConfig = new(Path.Combine(PathManager.PortConfigs.FullName, plugin.ConfigName));
        FileInfo globalConfig = new(Path.Combine(PathManager.GlobalConfigs.FullName, plugin.ConfigName));

        if (!portConfig.Exists && !globalConfig.Exists)
        {
            plugin.Config = new TConfig();
            Save(plugin.Config, portConfig.FullName);
            ConsoleLogger.Info($"[Config] Created default config for '{plugin.Name}' at {portConfig.FullName}");
            return;
        }

        FileInfo target = portConfig.Exists ? portConfig : globalConfig;

        try
        {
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
            File.WriteAllText(path, Serializer.Serialize(config));
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[Config] Failed to save config to '{path}': {e}");
        }
    }
}
