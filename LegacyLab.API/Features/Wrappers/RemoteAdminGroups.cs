using System;
using System.Collections.Generic;

using LegacyLab.API.Enums;

namespace LegacyLab.API.Features.Wrappers;

#if SERVER_IS_5
/// <summary>
/// Remote Admin groups at runtime. v5 has no Remote Admin groups; see the v6+ builds.
/// </summary>
public static class RemoteAdminGroups
{
    /// <summary>
    /// Gets a value indicating whether the running game version has Remote Admin groups.
    /// </summary>
    public static bool IsSupported => VersionSupport.IsSupported(GameFeature.RemoteAdminGroups);
}
#else

/// <summary>
/// Remote Admin groups (<c>config_remoteadmin</c> roles) at runtime: build a group from your own ranks, give it to a
/// player without touching the config, and resolve group names (v6+; v5 has no Remote Admin groups).
/// </summary>
/// <remarks>
/// A group given at runtime lasts until the player leaves or something else sets their group (Remote Admin
/// <c>setgroup</c>, a permissions reload of the game, another plugin). <c>PlayerEvents.PlayerGroupChanging</c> sees
/// every change.
/// </remarks>
public static class RemoteAdminGroups
{
    private static readonly Dictionary<UserGroup, string> CustomNames = new();

#if SERVER_GE_14
    private static Dictionary<string, UserGroup> GroupsOf(PermissionsHandler handler) => handler?.Groups;
#else
    private static Dictionary<string, UserGroup> GroupsOf(PermissionsHandler handler) => handler?._groups;
#endif

    /// <summary>
    /// Gets a value indicating whether the running game version has Remote Admin groups.
    /// </summary>
    public static bool IsSupported => VersionSupport.IsSupported(GameFeature.RemoteAdminGroups);

    /// <summary>
    /// Builds a group that is not in the config.
    /// </summary>
    /// <param name="name">The name LegacyLab reports for the group (<see cref="Player.RemoteAdminGroup"/>, which
    /// <see cref="Permissions"/> uses to pick a <c>permissions.yml</c> group).</param>
    /// <param name="badgeText">The badge text; empty for no badge.</param>
    /// <param name="badgeColor">The badge color (game color name, e.g. <c>red</c>); <c>none</c> for no badge.</param>
    /// <param name="permissions">The game permission bits; see <see cref="GetPermissionValue(IEnumerable{string})"/>.</param>
    /// <param name="cover">Whether the badge covers the player's global badge (v7+).</param>
    /// <param name="hiddenByDefault">Whether the badge starts hidden (v7+).</param>
    /// <param name="kickPower">The kick power (v9+).</param>
    /// <param name="requiredKickPower">The kick power needed to kick members (v9+).</param>
    /// <returns>The group, or <see langword="null"/> on v5.</returns>
    public static UserGroup Create(
        string name,
        string badgeText,
        string badgeColor,
        ulong permissions,
        bool cover = true,
        bool hiddenByDefault = false,
        byte kickPower = 0,
        byte requiredKickPower = 0)
    {
        UserGroup group = new()
        {
            BadgeText = badgeText ?? string.Empty,
            BadgeColor = string.IsNullOrEmpty(badgeColor) ? "default" : badgeColor,
#if SERVER_IS_6
            Permissions = (int)permissions,
#else
            Permissions = permissions,
            Cover = cover,
            HiddenByDefault = hiddenByDefault,
#endif
#if SERVER_GE_9
            KickPower = kickPower,
            RequiredKickPower = requiredKickPower,
#endif
        };

        if (!string.IsNullOrEmpty(name))
        {
            lock (CustomNames)
                CustomNames[group] = name;
        }

        return group;
    }

    /// <summary>
    /// Gets a group from the game's config by name.
    /// </summary>
    /// <param name="name">The group name.</param>
    /// <returns>The group, or <see langword="null"/>.</returns>
    public static UserGroup Get(string name)
    {
        PermissionsHandler handler = ServerStatic.PermissionsHandler;
        return handler == null || string.IsNullOrEmpty(name) ? null : handler.GetGroup(name);
    }

    /// <summary>
    /// Gets the name of a group: its key in the config, or the name given to <see cref="Create"/>.
    /// </summary>
    /// <param name="group">The group.</param>
    /// <returns>The name, or <see langword="null"/> if unknown.</returns>
    public static string GetName(UserGroup group)
    {
        if (group == null)
            return null;

        lock (CustomNames)
        {
            if (CustomNames.TryGetValue(group, out string custom))
                return custom;
        }

        PermissionsHandler handler = ServerStatic.PermissionsHandler;
        if (GroupsOf(handler) == null)
            return null;

        foreach (KeyValuePair<string, UserGroup> entry in GroupsOf(handler))
        {
            if (ReferenceEquals(entry.Value, group))
                return entry.Key;
        }

        return null;
    }

    /// <summary>
    /// Adds a group to the game's group list under <paramref name="name"/>, so Remote Admin <c>setgroup</c> and
    /// config lookups find it. Lasts until the game reloads its config.
    /// </summary>
    /// <param name="name">The group name.</param>
    /// <param name="group">The group.</param>
    /// <returns><see langword="true"/> if registered.</returns>
    public static bool Register(string name, UserGroup group)
    {
        PermissionsHandler handler = ServerStatic.PermissionsHandler;
        if (GroupsOf(handler) == null || string.IsNullOrEmpty(name) || group == null)
            return false;

        GroupsOf(handler)[name] = group;
        lock (CustomNames)
            CustomNames[group] = name;

        return true;
    }

    /// <summary>
    /// Gets the permission bits of game permission names (<c>KickingAndShortTermBanning</c>, <c>Noclip</c>, ...).
    /// Unknown names are skipped with a warning.
    /// </summary>
    /// <param name="names">The permission names.</param>
    /// <returns>The combined bits.</returns>
    public static ulong GetPermissionValue(IEnumerable<string> names)
    {
        ulong value = 0;
        PermissionsHandler handler = ServerStatic.PermissionsHandler;
        if (handler == null || names == null)
            return value;

        foreach (string name in names)
        {
            if (string.IsNullOrEmpty(name))
                continue;

            try
            {
#if SERVER_IS_6
                value |= (uint)handler.GetPermissionValue(name.Trim());
#else
                value |= handler.GetPermissionValue(name.Trim());
#endif
            }
            catch (Exception)
            {
                ConsoleLogger.Warn($"[RemoteAdminGroups] Unknown game permission '{name}'.");
            }
        }

        return value;
    }

    /// <summary>
    /// Gets the permission bits that grant everything.
    /// </summary>
    public static ulong FullPermissions =>
#if SERVER_IS_6
        ServerStatic.PermissionsHandler != null ? (uint)ServerStatic.PermissionsHandler.FullPerm : 0;
#else
        ServerStatic.PermissionsHandler != null ? ServerStatic.PermissionsHandler.FullPerm : 0;
#endif

    /// <summary>
    /// Gives <paramref name="player"/> a group right away (badge, Remote Admin access and game permissions).
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="group">The group, or <see langword="null"/> to take the current one away.</param>
    /// <param name="byAdmin">Whether the player is told the group was set by an administrator.</param>
    /// <returns><see langword="true"/> if the group is now <paramref name="group"/>.</returns>
    public static bool SetGroup(Player player, UserGroup group, bool byAdmin = true)
    {
        ServerRoles roles = player?.ServerRoles;
        if (roles == null || player.IsHost)
            return false;

#if SERVER_IS_6
        roles.SetGroup(group, false, byAdmin);
#elif SERVER_GE_7 && SERVER_LE_12
        roles.SetGroup(group, false, byAdmin, false);
#else
        roles.SetGroup(group, byAdmin, false);
#endif
        return ReferenceEquals(GetGroup(player), group);
    }

    /// <summary>
    /// Gives <paramref name="player"/> a group from the game's config.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="groupName">The group name.</param>
    /// <param name="byAdmin">Whether the player is told the group was set by an administrator.</param>
    /// <returns><see langword="true"/> if the group exists and was given.</returns>
    public static bool SetGroup(Player player, string groupName, bool byAdmin = true)
    {
        UserGroup group = Get(groupName);
        return group != null && SetGroup(player, group, byAdmin);
    }

    /// <summary>
    /// Re-applies the group the game's config assigns to <paramref name="player"/>, undoing runtime changes.
    /// Players without a config group keep their current group.
    /// </summary>
    /// <param name="player">The player.</param>
    public static void ResetGroup(Player player)
    {
        ServerRoles roles = player?.ServerRoles;
        if (roles == null || player.IsHost)
            return;

#if SERVER_IS_6
        roles.RefreshPermissions();
#else
        roles.RefreshPermissions(false);
#endif
    }

    /// <summary>
    /// Gets the current Remote Admin group of <paramref name="player"/>.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The group, or <see langword="null"/>.</returns>
    public static UserGroup GetGroup(Player player)
    {
#if SERVER_LE_8
        // v6-v8 do not store the group on ServerRoles; LegacyLab records it in the SetGroup patch.
        return player?.TrackedGroup;
#else
        return player?.ServerRoles?.Group;
#endif
    }
}
#endif
