using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

using MistakenLab.API.Features;
using MistakenLab.API.Loader;

namespace MistakenLab.API.Loader.Plugin;

public static class PluginLoader
{
    public static Dictionary<Plugin, Assembly> Plugins { get; } = new();

    public static void LoadAll()
    {
        DependencyLoader.LoadFrom(PathManager.GlobalDependencies);

        LoadFrom(PathManager.GlobalPlugins);

        foreach (Plugin plugin in Plugins.Keys.OrderBy(p => p.Priority))
            EnablePlugin(plugin);
    }

    public static void EnablePlugin(Plugin plugin)
    {
        try
        {
            // Prawdopodobnie do usunięcia kod :) Martwy kod który prawdopodbnie jak sie wywali, nie zmieni absolutnie nic
            if (plugin is Plugin<object> typed)
                typed.LoadConfig();

            Type pluginType = plugin.GetType();
            Type configBase = GetConfigBase(pluginType);

            if (configBase != null)
            {
                MethodInfo method = typeof(ConfigLoader).GetMethod(nameof(ConfigLoader.LoadConfig))!
                    .MakeGenericMethod(configBase.GetGenericArguments()[0]);

                method.Invoke(null, new object[] { plugin });
            }

            if (!plugin.IsEnabled)
            {
                ConsoleLogger.Info($"Skipped: {plugin.Name} (disabled via config)");
                return;
            }

            plugin.OnEnabled();
            ConsoleLogger.Info($"Enabled: {plugin.Name}");
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"Failed to enable '{plugin.Name}': {e}");
        }
    }

    public static void DisableAll()
    {
        foreach (Plugin plugin in Plugins.Keys)
        {
            try { plugin.OnDisabled(); }
            catch (Exception e) { ConsoleLogger.Error($"Failed to disable '{plugin.Name}': {e}"); }
        }

        Plugins.Clear();
    }

    private static void LoadFrom(DirectoryInfo directory)
    {
        foreach (FileInfo file in directory.GetFiles("*.dll", SearchOption.AllDirectories))
        {
            try
            {
                Assembly assembly = Assembly.Load(File.ReadAllBytes(file.FullName));

                foreach (Type type in assembly.GetTypes())
                {
                    if (type.IsAbstract || !type.IsSubclassOf(typeof(Plugin)))
                        continue;

                    if (Activator.CreateInstance(type) is not Plugin plugin)
                        continue;

                    Plugins.Add(plugin, assembly);
                    ConsoleLogger.Info($"Loaded: {plugin.Name} v{plugin.Version} by {plugin.Author}");
                }
            }
            catch (Exception e)
            {
                ConsoleLogger.Error($"Failed to load '{file.FullName}': {e}");
            }
        }
    }

    private static Type GetConfigBase(Type type)
    {
        while (type != null)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Plugin<>))
                return type;

            type = type.BaseType!;
        }

        return null;
    }
}
