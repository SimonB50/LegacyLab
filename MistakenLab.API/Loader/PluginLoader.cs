using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

using MistakenLab.API.Events;
using MistakenLab.API.Features;

namespace MistakenLab.API.Loader.Plugin;

public static class PluginLoader
{
    public static Dictionary<Plugin, Assembly> Plugins { get; } = new();

    private static readonly Dictionary<Plugin, List<EventModule>> PluginModules = new();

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
            if (plugin.AutoRegisterModules)
            {
                RegisterPluginModules(plugin);
            }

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
            try
            {
                UnregisterPluginModules(plugin);
                plugin.OnDisabled();
            }
            catch (Exception e)
            {
                ConsoleLogger.Error($"Failed to disable '{plugin.Name}': {e}");
            }
        }

        Plugins.Clear();
    }

    private static void RegisterPluginModules(Plugin plugin)
    {
        if (!Plugins.TryGetValue(plugin, out Assembly assembly) || assembly == null)
        {
            assembly = plugin.GetType().Assembly;
        }

        var modules = new List<EventModule>();
        foreach (Type type in assembly.GetTypes())
        {
            if (type.IsAbstract || !type.IsSubclassOf(typeof(EventModule)))
            {
                continue;
            }

            try
            {
                if (Activator.CreateInstance(type) is EventModule module)
                {
                    EventManager.RegisterHandler(module);
                    modules.Add(module);
                    ConsoleLogger.Info($"[{plugin.Name}] Registered EventModule: {type.Name}");
                }
            }
            catch (Exception ex)
            {
                ConsoleLogger.Error($"[{plugin.Name}] Failed to instantiate EventModule '{type.FullName}': {ex}");
            }
        }

        if (modules.Count > 0)
        {
            PluginModules[plugin] = modules;
        }
    }

    private static void UnregisterPluginModules(Plugin plugin)
    {
        if (PluginModules.TryGetValue(plugin, out var modules))
        {
            foreach (EventModule module in modules)
            {
                EventManager.UnregisterHandler(module);
            }

            PluginModules.Remove(plugin);
        }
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
