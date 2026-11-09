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

        PermissionGroup group = GetGroup(player);
        return group != null && group.Has(permission);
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

            Apply(SimpleYaml.Parse(File.ReadAllText(FilePath)));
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

    private static void Apply(Dictionary<string, object> root)
    {
        Dictionary<string, PermissionGroup> groups = new(StringComparer.OrdinalIgnoreCase);
        if (root.TryGetValue("groups", out object groupsValue) && groupsValue is Dictionary<string, object> groupsMap)
        {
            foreach (KeyValuePair<string, object> entry in groupsMap)
            {
                Dictionary<string, object> definition = entry.Value as Dictionary<string, object>;
                groups[entry.Key] = new PermissionGroup(
                    entry.Key,
                    ReadList(definition, "inherits"),
                    ReadList(definition, "permissions"));
            }
        }

        foreach (PermissionGroup group in groups.Values)
            group.Resolve(groups);

        Dictionary<string, string> members = new(StringComparer.OrdinalIgnoreCase);
        if (root.TryGetValue("members", out object membersValue) && membersValue is Dictionary<string, object> membersMap)
        {
            foreach (KeyValuePair<string, object> entry in membersMap)
            {
                if (entry.Value is not string groupName)
                    continue;

                if (!groups.ContainsKey(groupName))
                    ConsoleLogger.Warn($"[Permissions] Member '{entry.Key}' is assigned to unknown group '{groupName}'.");

                members[NormalizeUserId(entry.Key)] = groupName;
            }
        }

        // Commit only after the whole file was understood.
        Groups.Clear();
        foreach (KeyValuePair<string, PermissionGroup> entry in groups)
            Groups[entry.Key] = entry.Value;

        Members.Clear();
        foreach (KeyValuePair<string, string> entry in members)
            Members[entry.Key] = entry.Value;

        _defaultGroup = ReadString(root, "default_group") ?? "default";
        _remoteAdminGroup = ReadString(root, "remote_admin_group");
    }

    private static string ReadString(Dictionary<string, object> map, string key) =>
        map != null && map.TryGetValue(key, out object value) ? value as string : null;

    private static List<string> ReadList(Dictionary<string, object> map, string key)
    {
        List<string> result = new();
        if (map == null || !map.TryGetValue(key, out object value) || value == null)
            return result;

        if (value is string single)
        {
            result.Add(single);
            return result;
        }

        if (value is List<object> list)
        {
            foreach (object item in list)
            {
                if (item is string text && text.Length > 0)
                    result.Add(text);
            }
        }

        return result;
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
