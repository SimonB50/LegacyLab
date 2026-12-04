#if !SERVER_IS_5
using System;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Features.Wrappers;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Player;

/// <summary>
/// Raises <see cref="PlayerEvents.PlayerGroupChanging"/> and <see cref="PlayerEvents.PlayerGroupChanged"/> around
/// <c>ServerRoles.SetGroup</c> (v6+; one overload per version: v6 <c>(group, ovr, byAdmin)</c>, v7-v12
/// <c>(group, ovr, byAdmin, disp)</c>, v13 <c>(group, byAdmin, disp)</c>), and records the group on v6-v8, which do not
/// store it. Group changes made by handlers of these events do not raise them again.
/// </summary>
[HarmonyPatch(typeof(ServerRoles), nameof(ServerRoles.SetGroup))]
public static class GroupChangingPatch
{
    [ThreadStatic]
    private static int _depth;

    public static bool Prefix(ServerRoles __instance, ref UserGroup group, bool byAdmin, out GroupChange __state)
    {
        __state = null;
        PlayerWrapper player = __instance != null ? PlayerWrapper.Get(__instance.gameObject) : null;
        if (player == null || player.IsHost || _depth > 0)
            return true;

        UserGroup old = RemoteAdminGroups.GetGroup(player);
        if (old == null && group == null)
            return true;

        _depth++;
        try
        {
            var ev = new PlayerGroupChangingEventArgs(player, old, group, byAdmin);
            PlayerEvents.OnPlayerGroupChanging(ev);
            if (!ev.IsAllowed)
                return false;

            group = ev.NewGroup;
        }
        finally
        {
            _depth--;
        }

        __state = new GroupChange(player, old);
        return true;
    }

    public static void Postfix(ServerRoles __instance, UserGroup group, GroupChange __state, bool __runOriginal)
    {
        if (!__runOriginal)
            return;

#if SERVER_LE_8
        PlayerWrapper tracked = __state?.Player ?? (__instance != null ? PlayerWrapper.Get(__instance.gameObject) : null);
        if (tracked != null)
            tracked.TrackedGroup = group;
#endif
        if (__state == null)
            return;

        _depth++;
        try
        {
            PlayerEvents.OnPlayerGroupChanged(new PlayerGroupChangedEventArgs(__state.Player, __state.OldGroup, group));
        }
        finally
        {
            _depth--;
        }
    }

    /// <summary>
    /// The state passed from the prefix to the postfix.
    /// </summary>
    public sealed class GroupChange
    {
        internal GroupChange(PlayerWrapper player, UserGroup oldGroup)
        {
            Player = player;
            OldGroup = oldGroup;
        }

        internal PlayerWrapper Player { get; }

        internal UserGroup OldGroup { get; }
    }
}
#endif
