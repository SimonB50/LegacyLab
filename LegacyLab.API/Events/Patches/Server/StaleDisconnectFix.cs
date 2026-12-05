#if SERVER_GE_9
using System.Collections.Generic;

using HarmonyLib;

using Mirror;

namespace LegacyLab.API.Events.Patches.Server;

/// <summary>
/// Fixes the "limbo" after a kick or ban: a player who rejoins soon after being disconnected hangs after preauth.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="CharacterClassManager.DisconnectClient"/> sends the disconnect message and closes the connection 150
/// frames later in <see cref="CharacterClassManager._DisconnectAfterTimeout"/>. That close goes through the
/// transport by connection id only, and LiteNetLib4Mirror reuses ids. A client that rejoins in the meantime gets the
/// same id and is cut off halfway through joining. In idle mode (v10+, entered when the last player leaves) time
/// runs at 1%, so the window grows from about 3 seconds to several minutes.
/// </para>
/// <para>
/// This keeps the same delay but only closes the connection if it is still the live one for its id. Mirror creates a
/// new connection object on every connect, so a stale one is told apart by reference. UNET versions (v6-v8) already
/// check <c>isConnected</c> before closing and are not patched.
/// </para>
/// </remarks>
[HarmonyPatch(typeof(CharacterClassManager), nameof(CharacterClassManager._DisconnectAfterTimeout))]
public static class StaleDisconnectFix
{
    private const int DelayFrames = 150;

    public static bool Prefix(NetworkConnection conn, ref IEnumerator<float> __result)
    {
        __result = DisconnectAfterTimeout(conn);
        return false;
    }

    private static IEnumerator<float> DisconnectAfterTimeout(NetworkConnection conn)
    {
        for (int i = 0; i < DelayFrames; i++)
            yield return 0f;

        if (conn == null)
            yield break;

        if (IsLive(conn))
            conn.Disconnect();

#if SERVER_LE_10
        conn.Dispose();
#endif
    }

    private static bool IsLive(NetworkConnection conn)
        => NetworkServer.connections.TryGetValue(conn.connectionId, out var live) && ReferenceEquals(live, conn);
}
#endif
