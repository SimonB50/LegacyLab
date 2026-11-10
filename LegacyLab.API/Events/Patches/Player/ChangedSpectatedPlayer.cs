#if SERVER_GE_11
using System;
using System.Reflection;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Player;

using Mirror;

#if SERVER_GE_12
using PlayerRoles.Spectating;
#endif

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Player;

#if SERVER_IS_11
// v11: the client sends SpectatorManager.CmdSendPlayer(playerId); the server stores it in CurrentSpectatedPlayer.
[HarmonyPatch(typeof(SpectatorManager), nameof(SpectatorManager.UserCode_CmdSendPlayer))]
public static class ChangedSpectatedPlayerPatch
{
    public static void Prefix(SpectatorManager __instance, out ReferenceHub __state)
    {
        __state = __instance != null ? __instance.CurrentSpectatedPlayer : null;
    }

    public static void Postfix(SpectatorManager __instance, ReferenceHub __state)
    {
        if (__instance == null)
            return;

        ReferenceHub current = __instance.CurrentSpectatedPlayer;
        if (current == __state)
            return;

        PlayerWrapper player = PlayerWrapper.Get(__instance.gameObject);
        if (player == null)
            return;

        PlayerEvents.OnPlayerChangedSpectatedPlayer(
            new PlayerChangedSpectatedPlayerEventArgs(player, PlayerWrapper.Get(__state), PlayerWrapper.Get(current)));
    }
}
#else
// v12+: the client sends SpectatorNetworking.SpectatedNetIdSyncMessage; a lambda registered in SpectatorNetworking.Init
// stores it in SpectatorRole.SyncedSpectatedNetId. The lambda is found by its message parameter.
[HarmonyPatch]
public static class ChangedSpectatedPlayerPatch
{
    public static MethodBase TargetMethod()
    {
        Type closure = AccessTools.Inner(typeof(SpectatorNetworking), "<>c");
        return closure == null
            ? null
            : AccessTools.FirstMethod(closure, method =>
            {
                ParameterInfo[] parameters = method.GetParameters();
                return parameters.Length == 2 && parameters[1].ParameterType == typeof(SpectatorNetworking.SpectatedNetIdSyncMessage);
            });
    }

    public static void Prefix(NetworkConnection conn, out uint __state)
    {
        __state = TryGetSpectator(conn, out _, out SpectatorRole role) ? role.SyncedSpectatedNetId : 0U;
    }

    public static void Postfix(NetworkConnection conn, uint __state)
    {
        if (!TryGetSpectator(conn, out ReferenceHub hub, out SpectatorRole role) || role.SyncedSpectatedNetId == __state)
            return;

        PlayerWrapper player = PlayerWrapper.Get(hub);
        if (player == null)
            return;

        ReferenceHub.TryGetHubNetID(__state, out ReferenceHub oldTarget);
        ReferenceHub.TryGetHubNetID(role.SyncedSpectatedNetId, out ReferenceHub newTarget);
        PlayerEvents.OnPlayerChangedSpectatedPlayer(
            new PlayerChangedSpectatedPlayerEventArgs(player, PlayerWrapper.Get(oldTarget), PlayerWrapper.Get(newTarget)));
    }

    private static bool TryGetSpectator(NetworkConnection conn, out ReferenceHub hub, out SpectatorRole role)
    {
        hub = null;
        role = null;
        if (conn?.identity == null || !ReferenceHub.TryGetHubNetID(conn.identity.netId, out hub))
            return false;

        role = hub.roleManager.CurrentRole as SpectatorRole;
        return role != null;
    }
}
#endif
#endif
