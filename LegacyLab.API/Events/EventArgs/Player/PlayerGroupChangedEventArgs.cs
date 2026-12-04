#if !SERVER_IS_5
using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// A player's Remote Admin group changed (v6+).
/// </summary>
public class PlayerGroupChangedEventArgs
{
    public PlayerGroupChangedEventArgs(Features.Wrappers.Player player, UserGroup oldGroup, UserGroup newGroup)
    {
        Player = player;
        OldGroup = oldGroup;
        NewGroup = newGroup;
    }

    public Features.Wrappers.Player Player { get; }

    public UserGroup OldGroup { get; }

    public UserGroup NewGroup { get; }

    public string OldGroupName => RemoteAdminGroups.GetName(OldGroup);

    public string NewGroupName => RemoteAdminGroups.GetName(NewGroup);
}
#endif
