using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

using LegacyLab.API.Events.Patches.RemoteAdmin;
using LegacyLab.API.Features.Wrappers;
using LegacyLab.API.Loader;

namespace LegacyLab.API.Features;

/// <summary>
/// LegacyLab's permission system, independent of the game version (v5 has no permissions of its own).
/// Configured in <c>global/permissions.yml</c>; reload it with the <c>PERMS reload</c> Remote Admin command.
/// </summary>
/// <remarks>
/// <para>Every player belongs to exactly one group, resolved in this order:</para>
/// <list type="number">
/// <item>A registered <see cref="IPermissionProvider"/> (<see cref="Permissions.RegisterProvider"/>) that names a group.</item>
/// <item><c>members</c>: an explicit assignment by user id.</item>
/// <item>The player's Remote Admin group (<see cref="Player.RemoteAdminGroup"/>, v6+), if a group with the same name is defined.</item>
/// <item><c>remote_admin_group</c>, for players logged in to Remote Admin.</item>
/// <item><c>default_group</c>.</item>
/// </list>
/// <para>
/// Permissions are dot-separated nodes such as <c>myplugin.kick</c>. <c>myplugin.*</c> matches <c>myplugin</c> and
/// everything below it, <c>*</c> matches everything, and a leading <c>-</c> denies. Inherited entries are evaluated
/// first, then the group's own; the last matching entry wins. The server console has every permission.
/// </para>
/// <para>
/// Plugins can add their own source next to the file with <see cref="RegisterProvider"/>: a provider may decide a
/// permission directly or pick the player's group. Providers are asked newest first; the first answer wins and
/// <c>permissions.yml</c> decides when none answers. Providers survive <c>PERMS reload</c>.
/// </para>
/// </remarks>
public static class Permissions
{
    /// <summary>
    /// The permission required for the <c>PERMS</c> Remote Admin command.
    /// </summary>
    public const string ManagePermission = "legacylab.permissions";

    private const string FileName = "permissions.yml";

    private const string DefaultFile =
        "# LegacyLab permissions. Apply changes with the Remote Admin command: PERMS reload\n" +
        "#\n" +
        "# Every player belongs to one group, resolved in this order:\n" +
        "#   1. members            - explicit assignment by user id (76561198000000000@steam, 1234@discord, ...)\n" +
        "#   2. the player's Remote Admin group from config_remoteadmin, if a group with the same name exists below (v6+)\n" +
        "#   3. remote_admin_group - players logged in to Remote Admin (the only option on v5, which has no RA groups)\n" +
        "#   4. default_group\n" +
        "#\n" +
        "# Permissions are nodes like \"myplugin.kick\". \"myplugin.*\" matches the node and everything below it, \"*\"\n" +
        "# matches everything, and a leading \"-\" denies. Inherited entries come first; the last matching entry wins.\n" +
        "\n" +
        "default_group: default\n" +
        "remote_admin_group: admin\n" +
        "\n" +
        "members:\n" +
        "  # 76561198000000000@steam: owner\n" +
        "\n" +
        "groups:\n" +
        "  default:\n" +
        "    permissions: []\n" +
        "  admin:\n" +
        "    inherits: [default]\n" +
        "    permissions:\n" +
        "      - legacylab.*\n" +
        "      - -legacylab.permissions\n" +
        "  owner:\n" +
        "    inherits: [admin]\n" +
        "    permissions:\n" +
        "      - '*'\n";

    private static readonly Dictionary<string, PermissionGroup> Groups = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string> Members = new(StringComparer.OrdinalIgnoreCase);

    private static readonly List<IPermissionProvider> Providers = new();

    private static string _defaultGroup = "default";
    private static string _remoteAdminGroup;

    /// <summary>
    /// Gets the path of the permissions file.
    /// </summary>
    public static string FilePath => Path.Combine(PathManager.Global.FullName, FileName);

    /// <summary>
    /// Gets the configured groups by name.
    /// </summary>
    public static IDictionary<string, PermissionGroup> AllGroups => Groups;

    /// <summary>
    /// Determines whether <paramref name="player"/> has <paramref name="permission"/>.
    /// </summary>
    /// <param name="player">The player, or <see langword="null"/> for the server console.</param>
    /// <param name="permission">The permission node.</param>
    /// <returns><see langword="true"/> if granted.</returns>
    public static bool Has(Player player, string permission)
    {
        if (player == null || player.IsHost)
            return true;

        if (string.IsNullOrEmpty(permission))
            return true;

        foreach (IPermissionProvider provider in GetProviders())
        {
            bool? decision;
            try
            {
                decision = provider.HasPermission(player, permission);
            }
            catch (Exception e)
            {
                ConsoleLogger.Error($"[Permissions] Provider {provider.GetType().FullName} failed to check '{permission}': {e}");
                continue;
            }

            if (decision.HasValue)
                return decision.Value;
        }

        PermissionGroup group = GetGroup(player);
        return group != null && group.Has(permission);
    }

    /// <summary>
    /// Adds a permission source next to <c>permissions.yml</c>. Providers are asked newest first.
    /// </summary>
    /// <param name="provider">The provider.</param>
    public static void RegisterProvider(IPermissionProvider provider)
    {
        if (provider == null)
            return;

        lock (Providers)
        {
            Providers.Remove(provider);
            Providers.Insert(0, provider);
        }
    }

    /// <summary>
    /// Removes a provider added with <see cref="RegisterProvider"/>.
    /// </summary>
    /// <param name="provider">The provider.</param>
    /// <returns><see langword="true"/> if it was registered.</returns>
    public static bool UnregisterProvider(IPermissionProvider provider)
    {
        lock (Providers)
            return provider != null && Providers.Remove(provider);
    }

    /// <summary>
    /// Gets the registered providers, newest first.
    /// </summary>
    /// <returns>A copy of the provider list.</returns>
    public static List<IPermissionProvider> GetProviders()
    {
        lock (Providers)
            return new List<IPermissionProvider>(Providers);
    }

    /// <summary>
    /// Gets the permission group of <paramref name="player"/>.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The group, or <see langword="null"/> if none applies (not even the default group exists).</returns>
    public static PermissionGroup GetGroup(Player player)
    {
        string name = GetGroupName(player);
        return name != null && Groups.TryGetValue(name, out PermissionGroup group) ? group : null;
    }

    /// <summary>
    /// Gets the name of the permission group of <paramref name="player"/>.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The group name, or <see langword="null"/> if none applies.</returns>
    public static string GetGroupName(Player player)
    {
        if (player == null)
            return null;

        foreach (IPermissionProvider provider in GetProviders())
        {
            string provided;
            try
            {
                provided = provider.GetGroupName(player);
            }
            catch (Exception e)
            {
                ConsoleLogger.Error($"[Permissions] Provider {provider.GetType().FullName} failed to resolve a group: {e}");
                continue;
            }

            if (provided != null && Groups.ContainsKey(provided))
                return provided;
        }

        if (Members.TryGetValue(NormalizeUserId(player.UserId), out string member) && Groups.ContainsKey(member))
            return member;

        string remoteAdminGroup = player.RemoteAdminGroup;
        if (remoteAdminGroup != null && Groups.ContainsKey(remoteAdminGroup))
            return remoteAdminGroup;

        if (_remoteAdminGroup != null && player.HasRemoteAdminAccess && Groups.ContainsKey(_remoteAdminGroup))
            return _remoteAdminGroup;

        return Groups.ContainsKey(_defaultGroup) ? _defaultGroup : null;
    }

    /// <summary>
    /// Loads <c>permissions.yml</c>, creating it with defaults if it does not exist. On errors the previous
    /// configuration is kept.
    /// </summary>
    /// <returns><see langword="true"/> if the file was loaded.</returns>
    public static bool Reload()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                File.WriteAllText(FilePath, DefaultFile);
                ConsoleLogger.Info($"[Permissions] Created default permissions at {FilePath}");
            }

            List<string> warnings = new();
            PermissionsFile file = Yaml.Deserialize<PermissionsFile>(File.ReadAllText(FilePath), warnings);
            foreach (string warning in warnings)
                ConsoleLogger.Warn($"[Permissions] {warning}");

            Apply(file);
            ConsoleLogger.Info($"[Permissions] Loaded {Groups.Count} group(s) and {Members.Count} member(s).");
            return true;
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[Permissions] Failed to load {FilePath}, keeping the previous configuration: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// Loads the configuration and registers the <c>PERMS</c> command. Called once by the plugin loader.
    /// </summary>
    internal static void Initialize()
    {
        Reload();

        Hooks.Register(
            "PERMS",
            OnPermsCommand,
            description: "Manages LegacyLab permissions (reload, group, check, groups).",
            usage: new[] { "reload/group/check/groups", "[PlayerId]", "[Permission]" },
            permission: ManagePermission);
    }

    /// <summary>
    /// Normalizes a user id for comparison: bare SteamID64 values (used as ids on old versions) get the
    /// <c>@steam</c> suffix used by newer versions.
    /// </summary>
    internal static string NormalizeUserId(string userId)
    {
        if (string.IsNullOrEmpty(userId))
            return string.Empty;

        userId = userId.Trim();
        foreach (char c in userId)
        {
            if (c < '0' || c > '9')
                return userId;
        }

        return userId + "@steam";
    }

    private static void Apply(PermissionsFile file)
    {
        Dictionary<string, PermissionGroup> groups = new(StringComparer.OrdinalIgnoreCase);
        if (file.Groups != null)
        {
            foreach (KeyValuePair<string, GroupDefinition> entry in file.Groups)
            {
                GroupDefinition definition = entry.Value ?? new GroupDefinition();
                groups[entry.Key] = new PermissionGroup(
                    entry.Key,
                    definition.Inherits ?? new List<string>(),
                    definition.Permissions ?? new List<string>());
            }
        }

        foreach (PermissionGroup group in groups.Values)
            group.Resolve(groups);

        Dictionary<string, string> members = new(StringComparer.OrdinalIgnoreCase);
        if (file.Members != null)
        {
            foreach (KeyValuePair<string, string> entry in file.Members)
            {
                if (string.IsNullOrEmpty(entry.Value))
                    continue;

                if (!groups.ContainsKey(entry.Value))
                    ConsoleLogger.Warn($"[Permissions] Member '{entry.Key}' is assigned to unknown group '{entry.Value}'.");

                members[NormalizeUserId(entry.Key)] = entry.Value;
            }
        }

        // Commit only after the whole file was understood.
        Groups.Clear();
        foreach (KeyValuePair<string, PermissionGroup> entry in groups)
            Groups[entry.Key] = entry.Value;

        Members.Clear();
        foreach (KeyValuePair<string, string> entry in members)
            Members[entry.Key] = entry.Value;

        _defaultGroup = string.IsNullOrEmpty(file.DefaultGroup) ? "default" : file.DefaultGroup;
        _remoteAdminGroup = string.IsNullOrEmpty(file.RemoteAdminGroup) ? null : file.RemoteAdminGroup;
    }

    private static void OnPermsCommand(RaContext ctx)
    {
        string[] args = ctx.Arguments ?? new string[0];
        string action = args.Length > 1 ? args[1].ToLowerInvariant() : string.Empty;

        switch (action)
        {
            case "reload":
                bool reloaded = Reload();
                ctx.Reply(reloaded ? $"Permissions reloaded: {Groups.Count} group(s), {Members.Count} member(s)." : "Reload failed, see the server console.", reloaded);
                return;

            case "groups":
                StringBuilder list = new("Groups:");
                foreach (PermissionGroup group in Groups.Values)
                    list.Append("\n  ").Append(group.Name).Append(group.Inherits.Count > 0 ? " (inherits " + string.Join(", ", group.Inherits.ToArray()) + ")" : string.Empty);

                ctx.Reply(list.ToString(), true);
                return;

            case "group":
            case "check":
                Player target = args.Length > 2 && int.TryParse(args[2], out int id) ? Player.Get(id) : ctx.Sender;
                if (target == null)
                {
                    ctx.Reply("Player not found.", false);
                    return;
                }

                if (action == "group")
                {
                    ctx.Reply($"{target.Nickname} ({target.UserId}): group '{GetGroupName(target) ?? "-"}', RA group '{target.RemoteAdminGroup ?? "-"}', RA access {target.HasRemoteAdminAccess}.", true);
                    return;
                }

                if (args.Length < 4)
                {
                    ctx.Reply("Usage: PERMS check <PlayerId> <Permission>", false);
                    return;
                }

                ctx.Reply($"{target.Nickname} {(Has(target, args[3]) ? "HAS" : "does NOT have")} '{args[3]}' (group '{GetGroupName(target) ?? "-"}').", true);
                return;

            default:
                ctx.Reply("Usage: PERMS <reload|groups|group [PlayerId]|check <PlayerId> <Permission>>", false);
                return;
        }
    }
}

/// <summary>
/// A permission source a plugin adds next to <c>permissions.yml</c> (see <see cref="Permissions.RegisterProvider"/>),
/// e.g. ranks kept in a database.
/// </summary>
public interface IPermissionProvider
{
    /// <summary>
    /// Decides a permission directly.
    /// </summary>
    /// <param name="player">The player (never the server console).</param>
    /// <param name="permission">The permission node.</param>
    /// <returns><see langword="true"/> to grant, <see langword="false"/> to deny, <see langword="null"/> to leave it to
    /// the next provider and then to the player's group.</returns>
    bool? HasPermission(Player player, string permission);

    /// <summary>
    /// Picks the player's <c>permissions.yml</c> group.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>A group name defined in <c>permissions.yml</c>, or <see langword="null"/> to leave it to the next
    /// provider and then to the file. Unknown names are ignored.</returns>
    string GetGroupName(Player player);
}

/// <summary>
/// The layout of <c>permissions.yml</c>.
/// </summary>
internal sealed class PermissionsFile
{
    public string DefaultGroup { get; set; } = "default";

    public string RemoteAdminGroup { get; set; }

    public Dictionary<string, string> Members { get; set; } = new();

    public Dictionary<string, GroupDefinition> Groups { get; set; } = new();
}

/// <summary>
/// A group entry of <c>permissions.yml</c>.
/// </summary>
internal sealed class GroupDefinition
{
    public List<string> Inherits { get; set; } = new();

    public List<string> Permissions { get; set; } = new();
}

/// <summary>
/// A permission group from <c>permissions.yml</c>.
/// </summary>
public sealed class PermissionGroup
{
    private readonly List<string> _ownEntries;
    private readonly List<KeyValuePair<string, bool>> _effective = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="PermissionGroup"/> class.
    /// </summary>
    internal PermissionGroup(string name, List<string> inherits, List<string> permissions)
    {
        Name = name;
        Inherits = inherits;
        _ownEntries = permissions;
    }

    /// <summary>
    /// Gets the group name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the names of the groups this group inherits from.
    /// </summary>
    public List<string> Inherits { get; }

    /// <summary>
    /// Gets the group's own permission entries as written in the file (denials start with <c>-</c>).
    /// </summary>
    public IList<string> Permissions => _ownEntries.AsReadOnly();

    /// <summary>
    /// Determines whether this group grants <paramref name="permission"/>.
    /// </summary>
    /// <param name="permission">The permission node.</param>
    /// <returns><see langword="true"/> if the last matching entry allows it.</returns>
    public bool Has(string permission)
    {
        bool granted = false;
        foreach (KeyValuePair<string, bool> entry in _effective)
        {
            if (Matches(entry.Key, permission))
                granted = entry.Value;
        }

        return granted;
    }

    /// <summary>
    /// Builds the ordered entry list: inherited groups first (in declaration order), then the group's own entries.
    /// </summary>
    internal void Resolve(Dictionary<string, PermissionGroup> groups)
    {
        _effective.Clear();
        Collect(this, groups, new HashSet<string>(StringComparer.OrdinalIgnoreCase), _effective);
    }

    private static void Collect(PermissionGroup group, Dictionary<string, PermissionGroup> groups, HashSet<string> visiting, List<KeyValuePair<string, bool>> output)
    {
        if (!visiting.Add(group.Name))
        {
            ConsoleLogger.Warn($"[Permissions] Group '{group.Name}' inherits from itself; the cycle is ignored.");
            return;
        }

        foreach (string parentName in group.Inherits)
        {
            if (groups.TryGetValue(parentName, out PermissionGroup parent))
                Collect(parent, groups, visiting, output);
            else
                ConsoleLogger.Warn($"[Permissions] Group '{group.Name}' inherits from unknown group '{parentName}'.");
        }

        foreach (string entry in group._ownEntries)
        {
            bool deny = entry.StartsWith("-", StringComparison.Ordinal);
            string node = deny ? entry.Substring(1) : entry;
            if (node.Length > 0)
                output.Add(new KeyValuePair<string, bool>(node, !deny));
        }

        visiting.Remove(group.Name);
    }

    private static bool Matches(string pattern, string permission)
    {
        if (pattern == "*")
            return true;

        if (pattern.EndsWith(".*", StringComparison.Ordinal))
        {
            string prefix = pattern.Substring(0, pattern.Length - 2);
            return permission.Equals(prefix, StringComparison.OrdinalIgnoreCase)
                || permission.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase);
        }

        return permission.Equals(pattern, StringComparison.OrdinalIgnoreCase);
    }
}
