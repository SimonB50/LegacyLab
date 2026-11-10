using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

using LegacyLab.API.Events;
using LegacyLab.API.Features;
using LegacyLab.API.Features.Commands;

namespace LegacyLab.API.Loader.Plugin;

/// <summary>
/// Discovers, enables and disables plugins from the global plugins directory.
/// </summary>
public static class PluginLoader
{
    private static readonly Dictionary<Plugin, List<EventModule>> PluginModules = new();

    /// <summary>
    /// Gets every loaded plugin and the assembly it was loaded from.
    /// </summary>
    public static Dictionary<Plugin, Assembly> Plugins { get; } = new();

    /// <summary>
    /// Loads permissions, dependencies and plugins, then enables plugins in <see cref="Plugin.Priority"/> order.
    /// </summary>
    public static void LoadAll()
    {
        Timing.Initialize();

        Permissions.Initialize();
        DependencyLoader.LoadFrom(PathManager.GlobalDependencies);
        LoadFrom(PathManager.GlobalPlugins);

        foreach (Plugin plugin in Plugins.Keys.OrderBy(p => p.Priority))
            EnablePlugin(plugin);
    }

    /// <summary>
    /// Loads the plugin's config, calls <see cref="Plugin.OnEnabled"/> and registers its event modules.
    /// </summary>
    /// <param name="plugin">The plugin to enable.</param>
    public static void EnablePlugin(Plugin plugin)
    {
        try
        {
            plugin.LoadConfig();

            if (!plugin.IsEnabled)
            {
                ConsoleLogger.Info($"Skipped: {plugin.Name} (disabled via config)");
                return;
            }

            plugin.OnEnabled();

            if (plugin.AutoRegisterModules)
                RegisterModules(plugin);

            if (plugin.AutoRegisterCommands)
                RegisterCommands(plugin);

            ConsoleLogger.Info($"Enabled: {plugin.Name}");
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"Failed to enable '{plugin.Name}': {e}");
        }
    }

    /// <summary>
    /// Unregisters event modules and calls <see cref="Plugin.OnDisabled"/> for every plugin, then forgets them.
    /// </summary>
    public static void DisableAll()
    {
        foreach (Plugin plugin in Plugins.Keys)
        {
            try
            {
                UnregisterModules(plugin);
                plugin.OnDisabled();
                Timing.CancelOwnedBy(plugin);
                CommandManager.UnregisterOwnedBy(plugin);
            }
            catch (Exception e)
            {
                ConsoleLogger.Error($"Failed to disable '{plugin.Name}': {e}");
            }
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

                foreach (Type type in GetConcreteSubclasses(assembly, typeof(Plugin)))
                {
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

    private static void RegisterModules(Plugin plugin)
    {
        if (!Plugins.TryGetValue(plugin, out Assembly assembly) || assembly == null)
            assembly = plugin.GetType().Assembly;

        List<EventModule> modules = new();

        foreach (Type type in GetConcreteSubclasses(assembly, typeof(EventModule)))
        {
            try
            {
                EventModule module = (EventModule)Activator.CreateInstance(type);
                EventManager.RegisterHandler(module);
                modules.Add(module);
                ConsoleLogger.Info($"[{plugin.Name}] Registered EventModule: {type.Name}");
            }
            catch (Exception e)
            {
                ConsoleLogger.Error($"[{plugin.Name}] Failed to instantiate EventModule '{type.FullName}': {e}");
            }
        }

        if (modules.Count > 0)
            PluginModules[plugin] = modules;
    }

    private static void RegisterCommands(Plugin plugin)
    {
        if (!Plugins.TryGetValue(plugin, out Assembly assembly) || assembly == null)
            assembly = plugin.GetType().Assembly;

        int count = CommandManager.RegisterAll(assembly, plugin);
        if (count > 0)
            ConsoleLogger.Info($"[{plugin.Name}] Registered {count} command(s).");
    }

    private static void UnregisterModules(Plugin plugin)
    {
        if (!PluginModules.TryGetValue(plugin, out List<EventModule> modules))
            return;

        foreach (EventModule module in modules)
            EventManager.UnregisterHandler(module);

        PluginModules.Remove(plugin);
    }

    /// <summary>
    /// Gets the plugin whose assembly contains <paramref name="assembly"/>'s code, or <see langword="null"/>.
    /// </summary>
    /// <param name="assembly">An assembly, usually of a callback.</param>
    /// <returns>The owning plugin.</returns>
    internal static Plugin GetOwner(Assembly assembly)
    {
        if (assembly == null)
            return null;

        foreach (KeyValuePair<Plugin, Assembly> pair in Plugins)
        {
            if (pair.Value == assembly || pair.Key.GetType().Assembly == assembly)
                return pair.Key;
        }

        return null;
    }

    /// <summary>
    /// Gets a log prefix for code from <paramref name="assembly"/>: the owning plugin's name, else the assembly name.
    /// </summary>
    /// <param name="assembly">An assembly, usually of a callback.</param>
    /// <returns>The prefix.</returns>
    internal static string GetOwnerName(Assembly assembly)
    {
        if (assembly == null)
            return ConsoleLogger.DefaultPrefix;

        return GetOwner(assembly)?.Name ?? assembly.GetName().Name;
    }

    private static IEnumerable<Type> GetConcreteSubclasses(Assembly assembly, Type baseType) =>
        assembly.GetTypes().Where(type => !type.IsAbstract && type.IsSubclassOf(baseType));
}
