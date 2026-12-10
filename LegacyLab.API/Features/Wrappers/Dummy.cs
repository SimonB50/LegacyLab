using System;
using System.Collections.Generic;

using UnityEngine;

#if SERVER_GE_13
using Mirror;
#endif

using LegacyLab.API.Enums;

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// A server-controlled fake player. For the game it is a normal player (role, inventory, health, effects), so the
/// whole <see cref="Wrappers.Player"/> API works on it; it has no client behind it.
/// </summary>
/// <remarks>
/// Dummies are left out of role assignment at round start and of respawn waves. They still count as alive players of
/// their team for the round end, so give them a role that does not matter (the default <c>Tutorial</c>) or kill them.
/// Currently supported on v13; other versions return <see langword="null"/> from <see cref="Spawn(string)"/> and log a
/// warning once.
/// </remarks>
public class Dummy
{
#if SERVER_GE_13
    // Far away from the ids LiteNetLib gives real connections.
    private const int FirstConnectionId = 0x7FFF0000;
#endif

    private static readonly Dictionary<GameObject, Dummy> Dummies = new();

#if SERVER_GE_13
    private static int _nextConnectionId = FirstConnectionId;
#endif

    private Dummy(GameObject gameObject)
    {
        GameObject = gameObject;
    }

    /// <summary>
    /// Gets whether the running game version supports dummies.
    /// </summary>
    public static bool IsSupported => VersionSupport.IsSupported(GameFeature.Dummies);

    /// <summary>
    /// Gets all dummies that exist.
    /// </summary>
    public static List<Dummy> List
    {
        get
        {
            List<Dummy> list = new();
            foreach (Dummy dummy in Dummies.Values)
            {
                if (dummy.GameObject != null)
                    list.Add(dummy);
            }

            return list;
        }
    }

    /// <summary>
    /// Gets the dummy's player object.
    /// </summary>
    public GameObject GameObject { get; }

    /// <summary>
    /// Gets the player wrapper of the dummy (role, position, items, health, ... are controlled through it).
    /// </summary>
    public Player Player => GameObject != null ? Player.Get(GameObject) : null;

    /// <summary>
    /// Gets whether the dummy still exists.
    /// </summary>
    public bool IsValid => GameObject != null;

#if SERVER_GE_13
    internal DummyConnection Connection { get; private set; }
#endif

    /// <summary>
    /// Creates a dummy with the given nickname as <c>Tutorial</c>.
    /// </summary>
    /// <returns>The dummy, or <see langword="null"/> if dummies are not supported on this version.</returns>
    public static Dummy Spawn(string nickname) => Spawn(nickname, Enums.RoleType.Tutorial);

    /// <summary>
    /// Creates a dummy with the given nickname and role. The role is applied on the next frame, after the player object
    /// finished initializing.
    /// </summary>
    /// <returns>The dummy, or <see langword="null"/> if dummies are not supported on this version.</returns>
    public static Dummy Spawn(string nickname, Enums.RoleType role)
    {
#if SERVER_GE_13
        if (!NetworkServer.active || NetworkManager.singleton == null || NetworkManager.singleton.playerPrefab == null)
            return null;

        if (string.IsNullOrEmpty(nickname))
            nickname = "Dummy";

        GameObject gameObject = UnityEngine.Object.Instantiate(NetworkManager.singleton.playerPrefab);
        Dummy dummy = new(gameObject);
        Dummies[gameObject] = dummy;

        int connectionId = _nextConnectionId++;
        dummy.Connection = new DummyConnection(connectionId);
        if (!NetworkServer.AddPlayerForConnection(dummy.Connection, gameObject))
        {
            Dummies.Remove(gameObject);
            UnityEngine.Object.Destroy(gameObject);
            return null;
        }

        ReferenceHub hub = ReferenceHub.GetHub(gameObject);

        // A user id moves the player out of the "unverified" state, which would kick it after the auth timeout.
#if SERVER_GE_14
        // v14 has native dummies: this exact id switches the instance mode to Dummy (ReferenceHub.IsDummy), which the
        // game uses for the RA list, the dummy badge and emulating client messages (firearms, mouse look). Every dummy
        // shares it, so Player.Get(userId) cannot tell dummies apart; use the player id instead.
        hub.authManager.UserId = "ID_Dummy";
#else
        hub.authManager.UserId = $"dummy-{connectionId - FirstConnectionId + 1}@dummy";
#endif
        hub.nicknameSync.MyNick = nickname;

        if (role != null && role != Enums.RoleType.None)
        {
            Timing.NextFrame(() =>
            {
                Player player = dummy.Player;
                if (player != null)
                    player.SetRole(role);
            });
        }

        return dummy;
#else
        VersionSupport.Report(GameFeature.Dummies, "Dummy");
        return null;
#endif
    }

    /// <summary>
    /// Gets the dummy that owns a player object, or <see langword="null"/>.
    /// </summary>
    public static Dummy Get(GameObject gameObject) =>
        gameObject != null && Dummies.TryGetValue(gameObject, out Dummy dummy) ? dummy : null;

    /// <summary>
    /// Gets the dummy behind a player, or <see langword="null"/> for real players.
    /// </summary>
    public static Dummy Get(Player player) => player != null ? Get(player.GameObject) : null;

    /// <summary>
    /// Gets whether a player object is a dummy.
    /// </summary>
    public static bool IsDummy(GameObject gameObject) => gameObject != null && Dummies.ContainsKey(gameObject);

    /// <summary>
    /// Removes every dummy.
    /// </summary>
    public static void DestroyAll()
    {
        foreach (Dummy dummy in List)
            dummy.Destroy();

        Dummies.Clear();
    }

    /// <summary>
    /// Forgets dummies whose objects are gone (the game destroys player objects on round restart).
    /// </summary>
    internal static void ClearCache()
    {
        List<GameObject> dead = new();
        foreach (GameObject key in Dummies.Keys)
        {
            if (key == null)
                dead.Add(key);
        }

        foreach (GameObject key in dead)
            Dummies.Remove(key);
    }

    /// <summary>
    /// Removes the dummy from the server (players see it leave).
    /// </summary>
    public void Destroy()
    {
        if (GameObject == null)
            return;

#if SERVER_GE_13
        if (Connection != null)
        {
            // Destroys the player object and removes the connection from everything it was observing.
            NetworkServer.DestroyPlayerForConnection(Connection);
            Connection = null;
        }
        else
        {
            NetworkServer.Destroy(GameObject);
        }
#endif
        Dummies.Remove(GameObject);
    }

    public override string ToString() => $"Dummy {Player?.Nickname ?? "(destroyed)"} ({Player?.Id ?? 0})";

#if SERVER_GE_13
    /// <summary>
    /// A connection without a client: everything sent to it is dropped. It is not added to
    /// <see cref="NetworkServer.connections"/>, so it does not count as a connected client.
    /// </summary>
#if SERVER_GE_14
    internal sealed class DummyConnection : NetworkManagerUtils.Dummies.DummyNetworkConnection
    {
        // v14 has native dummies; derive from their connection so code that checks the connection type sees a dummy
        // too (ReferenceHub.IsDummy itself goes by the "ID_Dummy" user id, set in Spawn). Its id comes from the game's
        // own counter. Send, SendToTransport and UpdatePing are already no-ops there.
        public DummyConnection(int connectionId)
        {
        }
#else
    internal sealed class DummyConnection : NetworkConnectionToClient
    {
        public DummyConnection(int connectionId)
            : base(connectionId)
        {
        }

        public override string address => "dummy";

        public override void Send(ArraySegment<byte> segment, int channelId = 0)
        {
        }

        public override void SendToTransport(ArraySegment<byte> segment, int channelId = 0)
        {
        }

        public override void UpdatePing()
        {
        }
#endif

        /// <summary>
        /// Kicks and bans call this: remove the dummy instead of talking to a transport.
        /// </summary>
        public override void Disconnect()
        {
            if (!isReady)
                return;

            isReady = false;
            GameObject gameObject = identity != null ? identity.gameObject : null;
            Timing.NextFrame(() => Get(gameObject)?.Destroy());
        }
    }
#endif
}
