#if !SERVER_IS_5
using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// A player's Remote Admin group is about to change (v6+): on join from the config, Remote Admin <c>setgroup</c>,
/// <see cref="RemoteAdminGroups.SetGroup(Features.Wrappers.Player, UserGroup, bool)"/>, a password login, ...
/// </summary>
public class PlayerGroupChangingEventArgs
{
    public PlayerGroupChangingEventArgs(Features.Wrappers.Player player, UserGroup oldGroup, UserGroup newGroup, bool byAdmin)
    {
        Player = player;
        OldGroup = oldGroup;
        NewGroup = newGroup;
        ByAdmin = byAdmin;
    }

    public Features.Wrappers.Player Player { get; }

    /// <summary>
    /// Gets the current group, or <see langword="null"/>.
    /// </summary>
    public UserGroup OldGroup { get; }

    /// <summary>
    /// Gets or sets the group the player gets; <see langword="null"/> takes the group away.
    /// </summary>
    public UserGroup NewGroup { get; set; }

    /// <summary>
    /// Gets the name of <see cref="OldGroup"/> (see <see cref="RemoteAdminGroups.GetName"/>).
    /// </summary>
    public string OldGroupName => RemoteAdminGroups.GetName(OldGroup);

    /// <summary>
    /// Gets the name of <see cref="NewGroup"/> (see <see cref="RemoteAdminGroups.GetName"/>).
    /// </summary>
    public string NewGroupName => RemoteAdminGroups.GetName(NewGroup);

    /// <summary>
    /// Gets a value indicating whether the game reports the change as made by an administrator.
    /// </summary>
    public bool ByAdmin { get; }

    public bool IsAllowed { get; set; } = true;
}
#endif
