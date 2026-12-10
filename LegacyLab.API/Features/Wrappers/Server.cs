using System;
using System.Collections.Generic;
using System.Linq;

using LegacyLab.API.Events.Patches.RemoteAdmin;

#if SERVER_GE_8 && SERVER_LE_11
using RemoteAdmin;

using UnityEngine;
#endif

namespace LegacyLab.API.Features.Wrappers;

public static partial class Server
{
    public static IEnumerable<Player> Players => Player.List;

    public static int PlayerCount => Player.Count;

    public static void Broadcast(string message, ushort duration = 5, bool monospaced = false)
    {
        if (string.IsNullOrEmpty(message) || duration < 1)
            return;

#if SERVER_LE_7
        foreach (Player player in Player.List)
        {
            player.Broadcast(message, duration, monospaced);
        }
#elif SERVER_IS_8
        GetBroadcastComponent()?.CallRpcAddElement(message, duration, monospaced);
#elif SERVER_IS_9
        GetBroadcastComponent()?.RpcAddElement(message, duration, monospaced);
#elif SERVER_GE_10 && SERVER_LE_11
        var flags = (global::Broadcast.BroadcastFlags)(monospaced ? 1 : 0);
        GetBroadcastComponent()?.RpcAddElement(message, duration, flags);
#elif SERVER_GE_12
        var flags = (global::Broadcast.BroadcastFlags)(monospaced ? 1 : 0);
        global::Broadcast.Singleton?.RpcAddElement(message, duration, flags);
#endif
    }

    public static void ClearBroadcasts()
    {
#if SERVER_IS_8
        GetBroadcastComponent()?.CallRpcClearElements();
#elif SERVER_GE_9 && SERVER_LE_11
        GetBroadcastComponent()?.RpcClearElements();
#elif SERVER_GE_12
        global::Broadcast.Singleton?.RpcClearElements();
#endif
    }

    public static void ShowHint(string message, float duration = 3f)
    {
        if (string.IsNullOrEmpty(message) || duration <= 0f)
            return;

        foreach (Player player in Player.List)
        {
            player.ShowHint(message, duration);
        }
    }

    /// <summary>
    /// Bans a player who is on the server (user id, and IP when <c>ip_banning</c> is enabled) and disconnects them.
    /// See <see cref="Bans"/> for bans without the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="reason">The reason.</param>
    /// <param name="duration">The ban length in seconds.</param>
    /// <param name="issuer">The issuing player, or <see langword="null"/> for the server.</param>
    /// <returns><see langword="true"/> if the game accepted the ban.</returns>
    public static bool BanPlayer(Player player, string reason, long duration, Player issuer = null) =>
        Bans.Ban(player, SecondsToTimeSpan(duration), reason, issuer);

    /// <summary>
    /// Bans an IP address; nobody needs to be on the server. Online players from it are disconnected.
    /// </summary>
    /// <param name="ip">The IP address.</param>
    /// <param name="duration">The ban length in seconds.</param>
    /// <param name="reason">The reason.</param>
    /// <param name="issuer">The issuer name stored with the ban.</param>
    /// <returns><see langword="true"/> if the ban was written.</returns>
    public static bool BanIp(string ip, long duration, string reason = "", string issuer = "Server") =>
        Bans.BanIp(ip, SecondsToTimeSpan(duration), reason, issuer);

    /// <summary>
    /// Bans a user id; the player does not need to be on the server. Online players with it are disconnected.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="duration">The ban length in seconds.</param>
    /// <param name="reason">The reason.</param>
    /// <param name="issuer">The issuer name stored with the ban.</param>
    /// <returns><see langword="true"/> if the ban was written.</returns>
    public static bool BanUserId(string userId, long duration, string reason = "", string issuer = "Server") =>
        Bans.BanUserId(userId, SecondsToTimeSpan(duration), reason, issuer);

    /// <summary>
    /// Registers a Remote Admin command, or a hook running before a built-in command with the same name.
    /// Same as <see cref="Hooks.Register"/>.
    /// </summary>
    /// <param name="program">The command name.</param>
    /// <param name="handler">The handler. Call <see cref="RaContext.Reply"/> to handle the command.</param>
    /// <param name="description">The description shown in Remote Admin (v11+).</param>
    /// <param name="usage">The usage arguments shown in Remote Admin (v11+).</param>
    /// <param name="aliases">Alternative command names.</param>
    /// <param name="permission">A LegacyLab permission the sender must have.</param>
    public static void RegisterRaCommand(
        string program,
        Action<RaContext> handler,
        string description = null,
        string[] usage = null,
        string[] aliases = null,
        string permission = null) =>
        Hooks.Register(program, handler, description, usage, aliases, permission);

    /// <summary>
    /// Removes a command registered with <see cref="RegisterRaCommand"/>.
    /// </summary>
    /// <param name="program">The command name.</param>
    /// <returns><see langword="true"/> if it was registered.</returns>
    public static bool UnregisterRaCommand(string program) => Hooks.Unregister(program);

    public static void SendConsoleMessage(string message, string color = "yellow")
    {
        if (string.IsNullOrEmpty(message))
            return;

        foreach (Player player in Player.List)
        {
            player.SendConsoleMessage(message, color);
        }
    }

    private static TimeSpan SecondsToTimeSpan(long seconds) =>
        seconds <= 0 ? TimeSpan.Zero : seconds >= TimeSpan.MaxValue.TotalSeconds ? TimeSpan.MaxValue : TimeSpan.FromSeconds(seconds);

#if SERVER_GE_8 && SERVER_LE_11
    private static global::Broadcast cachedBroadcast;

    private static global::Broadcast GetBroadcastComponent()
    {
        if (cachedBroadcast != null)
            return cachedBroadcast;

        if (PlayerManager.localPlayer != null)
        {
            var bc = PlayerManager.localPlayer.GetComponent<global::Broadcast>();
            if (bc != null)
            {
                cachedBroadcast = bc;
                return bc;
            }
        }

        if (QueryProcessor.Localplayer != null)
        {
            var bc = QueryProcessor.Localplayer.GetComponent<global::Broadcast>();
            if (bc != null)
            {
                cachedBroadcast = bc;
                return bc;
            }
        }

        cachedBroadcast = UnityEngine.Object.FindObjectOfType<global::Broadcast>();
        return cachedBroadcast;
    }
#endif
}
