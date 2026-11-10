using System;

namespace LegacyLab.API.Features.Commands;

/// <summary>
/// Where a command can be typed.
/// </summary>
[Flags]
public enum CommandType
{
    /// <summary>
    /// The Remote Admin panel (and, on v9+, <c>/command</c> in the server console).
    /// </summary>
    RemoteAdmin = 1,

    /// <summary>
    /// The server console (without a leading slash).
    /// </summary>
    ServerConsole = 2,

    /// <summary>
    /// A player's game console as <c>.command</c>. Only v8+ clients have one.
    /// </summary>
    PlayerConsole = 4,

    /// <summary>
    /// Every source.
    /// </summary>
    All = RemoteAdmin | ServerConsole | PlayerConsole,
}

/// <summary>
/// Turns a method into a command. The method must take a single <see cref="CommandContext"/> parameter and return
/// <see langword="void"/>; it may be static, or an instance method of a class with a parameterless constructor (or of
/// the plugin class itself).
/// </summary>
/// <remarks>
/// Commands in a plugin's assembly are registered when the plugin is enabled (while
/// <see cref="Loader.Plugin.Plugin.AutoRegisterCommands"/> is <see langword="true"/>) and removed when it is disabled.
/// Other classes can be registered with <see cref="CommandManager.Register(Type, object)"/>.
/// <example>
/// <code>
/// [Command("heal", CommandType.RemoteAdmin | CommandType.ServerConsole, Permission = "myplugin.heal",
///          Aliases = new[] { "hp" }, Description = "Heals players.", Usage = "&lt;players&gt;")]
/// public static void Heal(CommandContext ctx)
/// {
///     if (ctx.Arguments.Length == 0) { ctx.ReplyUsage(); return; }
///     foreach (Player player in ctx.GetPlayers(0)) player.Heal();
///     ctx.Reply("Done!");
/// }
/// </code>
/// </example>
/// </remarks>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class CommandAttribute : Attribute
{
    public CommandAttribute(string name, CommandType types = CommandType.RemoteAdmin)
    {
        Name = name;
        Types = types;
    }

    /// <summary>
    /// Gets the command name (case-insensitive).
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets where the command can be typed.
    /// </summary>
    public CommandType Types { get; }

    /// <summary>
    /// Gets or sets other names of the command.
    /// </summary>
    public string[] Aliases { get; set; }

    /// <summary>
    /// Gets or sets the permission node (see <see cref="Permissions"/>) required to run the command. The server console
    /// always has every permission.
    /// </summary>
    public string Permission { get; set; }

    /// <summary>
    /// Gets or sets a short description (shown in the Remote Admin help on v11+).
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the arguments, e.g. <c>"&lt;players&gt; [amount]"</c> (used by <see cref="CommandContext.ReplyUsage"/>).
    /// </summary>
    public string Usage { get; set; }
}
