using System.Collections.Generic;
using System.Linq;

#if SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
using RemoteAdmin;

using UnityEngine;
#endif

namespace MistakenLab.API.Features.Wrappers;

public static class Server
{
    public static IEnumerable<Player> Players => Player.List;

    public static int PlayerCount => Player.Count;

    public static void Broadcast(string message, ushort duration = 5, bool monospaced = false)
    {
        if (string.IsNullOrEmpty(message) || duration < 1)
            return;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7
        foreach (Player player in Player.List)
        {
            player.Broadcast(message, duration, monospaced);
        }
#elif SERVER_IS_8
        GetBroadcastComponent()?.CallRpcAddElement(message, duration, monospaced);
#elif SERVER_IS_9
        GetBroadcastComponent()?.RpcAddElement(message, duration, monospaced);
#elif SERVER_IS_10 || SERVER_IS_11
        var flags = (global::Broadcast.BroadcastFlags)(monospaced ? 1 : 0);
        GetBroadcastComponent()?.RpcAddElement(message, duration, flags);
#elif SERVER_IS_12 || SERVER_IS_13
        var flags = (global::Broadcast.BroadcastFlags)(monospaced ? 1 : 0);
        global::Broadcast.Singleton?.RpcAddElement(message, duration, flags);
#endif
    }

    public static void ClearBroadcasts()
    {
#if SERVER_IS_8
        GetBroadcastComponent()?.CallRpcClearElements();
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        GetBroadcastComponent()?.RpcClearElements();
#elif SERVER_IS_12 || SERVER_IS_13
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

    public static void SendConsoleMessage(string message, string color = "yellow")
    {
        if (string.IsNullOrEmpty(message))
            return;

        foreach (Player player in Player.List)
        {
            player.SendConsoleMessage(message, color);
        }
    }

#if SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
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

        cachedBroadcast = Object.FindObjectOfType<global::Broadcast>();
        return cachedBroadcast;
    }
#endif
}
