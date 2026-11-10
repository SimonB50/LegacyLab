using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using LegacyLab.API.Loader.Plugin;

using Player = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Features.Commands;

/// <summary>
/// A command registered through <see cref="CommandAttribute"/>.
/// </summary>
public sealed class CommandInfo
{
    internal CommandInfo(CommandAttribute attribute, MethodInfo method, object target, Plugin owner)
    {
        Name = attribute.Name;
        Types = attribute.Types;
        Aliases = attribute.Aliases ?? new string[0];
        Permission = attribute.Permission;
        Description = attribute.Description;
        Usage = attribute.Usage;
        Method = method;
        Target = target;
        Owner = owner;
    }

    public string Name { get; }

    public CommandType Types { get; }

    public string[] Aliases { get; }

    public string Permission { get; }

    public string Description { get; }

    public string Usage { get; }

    /// <summary>
    /// Gets the plugin that registered the command, or <see langword="null"/>.
    /// </summary>
    public Plugin Owner { get; }

    internal MethodInfo Method { get; }

    internal object Target { get; }

    internal Action<CommandContext> Invoker { get; set; }
}

/// <summary>
/// Registers <see cref="CommandAttribute"/> methods and runs them for Remote Admin, server console and player console
/// commands. They run after the command events (<c>RemoteAdminCommandExecuting</c>, <c>ConsoleCommandExecuting</c>,
/// <c>PlayerConsoleCommandExecuting</c>), so blocking an event also blocks the command. Works on every version (the
/// player console exists from v8).
/// </summary>
public static class CommandManager
{
    private static readonly Dictionary<string, CommandInfo> RemoteAdmin = new(StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, CommandInfo> ServerConsole = new(StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, CommandInfo> PlayerConsole = new(StringComparer.OrdinalIgnoreCase);

    private static readonly List<CommandInfo> Registered = new();

    /// <summary>
    /// Gets every registered command.
    /// </summary>
    public static IEnumerable<CommandInfo> Commands => Registered;

    /// <summary>
    /// Registers every <see cref="CommandAttribute"/> method declared in <paramref name="assembly"/>.
    /// </summary>
    /// <param name="assembly">The assembly to scan.</param>
    /// <param name="plugin">The owning plugin; its instance is used for instance methods declared on its class.</param>
    /// <returns>The number of commands registered.</returns>
    public static int RegisterAll(Assembly assembly, Plugin plugin = null)
    {
        if (assembly == null)
            return 0;

        Type[] types;
        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException e)
        {
            types = e.Types.Where(t => t != null).ToArray();
        }

        int count = 0;
        foreach (Type type in types)
            count += Register(type, plugin != null && type.IsInstanceOfType(plugin) ? plugin : null, plugin);

        return count;
    }

    /// <summary>
    /// Registers every <see cref="CommandAttribute"/> method declared in <paramref name="type"/>.
    /// </summary>
    /// <param name="type">The type to scan.</param>
    /// <param name="instance">The instance for instance methods; when <see langword="null"/>, one is created with the
    /// parameterless constructor if the type has instance commands.</param>
    /// <returns>The number of commands registered.</returns>
    public static int Register(Type type, object instance = null) =>
        Register(type, instance, PluginLoader.GetOwner(type?.Assembly));

    /// <summary>
    /// Removes every command registered by <paramref name="plugin"/>. Called automatically when a plugin is disabled.
    /// </summary>
    /// <param name="plugin">The plugin.</param>
    public static void UnregisterOwnedBy(Plugin plugin)
    {
        if (plugin == null)
            return;

        foreach (CommandInfo command in Registered.Where(c => c.Owner == plugin).ToList())
            Unregister(command);
    }

    /// <summary>
    /// Removes a registered command.
    /// </summary>
    /// <param name="command">The command.</param>
    public static void Unregister(CommandInfo command)
    {
        if (command == null || !Registered.Remove(command))
            return;

        foreach (string name in AllNames(command))
        {
            RemoveIfSame(RemoteAdmin, name, command);
            RemoveIfSame(ServerConsole, name, command);
            RemoveIfSame(PlayerConsole, name, command);
        }

#if SERVER_GE_11
        if ((command.Types & CommandType.RemoteAdmin) != 0)
            Events.Patches.RemoteAdmin.Hooks.UnregisterCommandMetadata(command.Name);
#endif
    }

    private static int Register(Type type, object instance, Plugin owner)
    {
        if (type == null || type.IsGenericTypeDefinition)
            return 0;

        int count = 0;
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        foreach (MethodInfo method in type.GetMethods(flags))
        {
            if (method.GetCustomAttributes(typeof(CommandAttribute), false).FirstOrDefault() is not CommandAttribute attribute)
                continue;

            string prefix = owner?.Name ?? ConsoleLogger.DefaultPrefix;
            ParameterInfo[] parameters = method.GetParameters();
            if (method.ReturnType != typeof(void) || parameters.Length != 1 || parameters[0].ParameterType != typeof(CommandContext))
            {
                ConsoleLogger.Error($"[Commands] {type.FullName}.{method.Name} must be 'void {method.Name}(CommandContext ctx)'; command '{attribute.Name}' skipped.", prefix);
                continue;
            }

            if (string.IsNullOrEmpty(attribute.Name) || attribute.Name.IndexOf(' ') >= 0)
            {
                ConsoleLogger.Error($"[Commands] {type.FullName}.{method.Name} has an empty or invalid command name; skipped.", prefix);
                continue;
            }

            object target = null;
            if (!method.IsStatic)
            {
                instance ??= CreateInstance(type, prefix);
                if (instance == null)
                    continue;

                target = instance;
            }

            var command = new CommandInfo(attribute, method, target, owner);
            command.Invoker = (Action<CommandContext>)(method.IsStatic
                ? Delegate.CreateDelegate(typeof(Action<CommandContext>), method)
                : Delegate.CreateDelegate(typeof(Action<CommandContext>), target, method));

            if (Add(command, prefix))
                count++;
        }

        return count;
    }

    private static bool Add(CommandInfo command, string prefix)
    {
        // Refuse a name that another command already uses for the same source, so a plugin cannot silently hijack one.
        foreach (string name in AllNames(command))
        {
            foreach (Dictionary<string, CommandInfo> map in MapsFor(command.Types))
            {
                if (map.TryGetValue(name, out CommandInfo existing))
                {
                    ConsoleLogger.Warn($"[Commands] '{name}' is already registered by {existing.Owner?.Name ?? "another handler"}; '{command.Name}' skipped.", prefix);
                    return false;
                }
            }

            if ((command.Types & CommandType.RemoteAdmin) != 0 && Events.Patches.RemoteAdmin.Hooks.TryGetHandler(name, out _))
            {
                ConsoleLogger.Warn($"[Commands] '{name}' is already a Remote Admin hook (Hooks.Register); '{command.Name}' skipped.", prefix);
                return false;
            }
        }

        foreach (string name in AllNames(command))
        {
            foreach (Dictionary<string, CommandInfo> map in MapsFor(command.Types))
                map[name] = command;
        }

        Registered.Add(command);

#if SERVER_GE_11
        if ((command.Types & CommandType.RemoteAdmin) != 0)
        {
            Events.Patches.RemoteAdmin.Hooks.RegisterCommandMetadata(
                command.Name,
                command.Description ?? "Plugin command.",
                string.IsNullOrEmpty(command.Usage) ? null : new[] { command.Usage },
                command.Aliases.Length > 0 ? command.Aliases : null);
        }
#endif
        return true;
    }

    /// <summary>
    /// Runs the registered command named <paramref name="name"/> for <paramref name="source"/>, if any. Called by the
    /// command patches after the command events, so a plugin that blocks the event also blocks the command.
    /// </summary>
    /// <returns>Whether a command handled the input.</returns>
    internal static bool TryExecute(CommandType source, Player sender, string name, string[] arguments, string query, out string response, out bool success)
    {
        response = null;
        success = true;
        if (string.IsNullOrEmpty(name) || !MapFor(source).TryGetValue(name, out CommandInfo command))
            return false;

        CommandContext ctx = Run(command, source, sender, name, arguments, query);
        response = ctx.ResponseText ?? "Done.";
        success = ctx.ResponseSuccess;
        return true;
    }

    private static CommandContext Run(CommandInfo command, CommandType source, Player sender, string usedName, string[] arguments, string query)
    {
        var ctx = new CommandContext(command, source, sender, usedName, arguments, query);

        if (!string.IsNullOrEmpty(command.Permission) && !Permissions.Has(sender, command.Permission))
        {
            ctx.Reply($"You don't have permission to use {command.Name} ({command.Permission}).", false);
            return ctx;
        }

        try
        {
            command.Invoker(ctx);
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[Commands] '{command.Name}' ({command.Method.DeclaringType?.FullName}.{command.Method.Name}) threw:\n{e}", command.Owner?.Name ?? ConsoleLogger.DefaultPrefix);
            ctx.Reply($"Command failed: {e.Message}", false);
        }

        return ctx;
    }

    private static object CreateInstance(Type type, string prefix)
    {
        try
        {
            return Activator.CreateInstance(type, true);
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[Commands] Cannot create {type.FullName} for its instance commands (needs a parameterless constructor): {e.Message}", prefix);
            return null;
        }
    }

    private static IEnumerable<string> AllNames(CommandInfo command)
    {
        yield return command.Name;
        foreach (string alias in command.Aliases)
        {
            if (!string.IsNullOrEmpty(alias))
                yield return alias;
        }
    }

    private static Dictionary<string, CommandInfo> MapFor(CommandType source) => source switch
    {
        CommandType.ServerConsole => ServerConsole,
        CommandType.PlayerConsole => PlayerConsole,
        _ => RemoteAdmin,
    };

    private static IEnumerable<Dictionary<string, CommandInfo>> MapsFor(CommandType types)
    {
        if ((types & CommandType.RemoteAdmin) != 0)
            yield return RemoteAdmin;
        if ((types & CommandType.ServerConsole) != 0)
            yield return ServerConsole;
        if ((types & CommandType.PlayerConsole) != 0)
            yield return PlayerConsole;
    }

    private static void RemoveIfSame(Dictionary<string, CommandInfo> map, string name, CommandInfo command)
    {
        if (map.TryGetValue(name, out CommandInfo existing) && existing == command)
            map.Remove(name);
    }

    private static string FirstWord(string query)
    {
        if (string.IsNullOrEmpty(query))
            return null;

        string trimmed = query.Trim();
        int space = trimmed.IndexOf(' ');
        return space < 0 ? trimmed : trimmed.Substring(0, space);
    }
}
