using System.Collections.Generic;
using System.Linq;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using InventorySystem;

using PlayerStatsSystem;

#endif
using MistakenLab.API.Enums;

using RemoteAdmin;

#if SERVER_IS_12 || SERVER_IS_13
using PlayerRoles;

#endif

using UnityEngine;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
using UnityEngine.Networking;
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using Mirror;
#endif

namespace MistakenLab.API.Features.Wrappers;

public class Player
{
    public GameObject GameObject { get; }

    #region Cache

    private static Dictionary<GameObject, Player> Dictionary { get; } = new();

    private static Dictionary<string, Player> UserIdsCache { get; } = new();

    private static Dictionary<int, Player> IdsCache { get; } = new();

    public static IEnumerable<Player> List => Dictionary.Values;

    #endregion

    #region Components

    public CharacterClassManager CharacterClassManager => GameObject.GetComponent<CharacterClassManager>();

    public PlayerStats PlayerStats => GameObject.GetComponent<PlayerStats>();

    public Inventory Inventory => GameObject.GetComponent<Inventory>();

    public ServerRoles ServerRoles => GameObject.GetComponent<ServerRoles>();

    public QueryProcessor QueryProcessor => GameObject.GetComponent<QueryProcessor>();

    public NicknameSync NicknameSync => GameObject.GetComponent<NicknameSync>();

    public NetworkIdentity NetworkIdentity => GameObject.GetComponent<NetworkIdentity>();

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public ReferenceHub ReferenceHub => GameObject.GetComponent<ReferenceHub>();
#endif

#if SERVER_IS_12 || SERVER_IS_13
    public PlayerRoleManager PlayerRoleManager => GameObject.GetComponent<PlayerRoleManager>();
#endif

    #endregion

    public Player(GameObject gameObject)
    {
        GameObject = gameObject;
    }

    #region Properties

    public int Id =>
#if SERVER_IS_5
        QueryProcessor != null ? QueryProcessor.playerID : -1;
#elif SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        QueryProcessor != null ? QueryProcessor.PlayerId : -1;
#elif SERVER_IS_12 || SERVER_IS_13
        ReferenceHub != null ? ReferenceHub.PlayerId : -1;
#endif

    public string UserId =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        CharacterClassManager != null ? CharacterClassManager.SteamId : string.Empty;
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12
        CharacterClassManager != null ? CharacterClassManager.UserId : string.Empty;
#elif SERVER_IS_13
        ReferenceHub?.authManager != null ? ReferenceHub.authManager.UserId : string.Empty;
#endif

    public bool IsHost => GameObject != null && (GameObject.name == "Host" || (NetworkIdentity != null && NetworkIdentity.isLocalPlayer));

    public string Nickname =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        NicknameSync != null ? NicknameSync.myNick : string.Empty;
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        NicknameSync != null ? NicknameSync.MyNick : string.Empty;
#endif

    public NetworkConnection Connection => NetworkIdentity != null ? NetworkIdentity.connectionToClient : null;

    public string IpAddress =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12
        Connection != null ? Connection.address : string.Empty;
#elif SERVER_IS_13
        Connection is NetworkConnectionToClient conn ? conn.address : string.Empty;
#endif

    public bool IsVerified =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        CharacterClassManager != null && CharacterClassManager.IsVerified;
#elif SERVER_IS_12
        CharacterClassManager != null && CharacterClassManager.InstanceMode != ClientInstanceMode.Unverified;
#elif SERVER_IS_13
        ReferenceHub?.authManager != null && ReferenceHub.authManager.InstanceMode != CentralAuth.ClientInstanceMode.Unverified;
#endif

    public Enums.RoleType RoleType
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        get => CharacterClassManager != null ? new Enums.RoleType(CharacterClassManager.curClass) : Enums.RoleType.None;
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        get => CharacterClassManager != null ? new Enums.RoleType(CharacterClassManager.CurClass) : Enums.RoleType.None;
#elif SERVER_IS_12 || SERVER_IS_13
        get => PlayerRoleManager != null ? new Enums.RoleType(PlayerRoleManager.CurrentRole.RoleTypeId) : Enums.RoleType.None;
#endif
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        set => CharacterClassManager?.SetPlayersClass(value.Value, GameObject);
#elif SERVER_IS_11
        set => CharacterClassManager?.SetPlayersClass(value.Value, GameObject, CharacterClassManager.SpawnReason.ForceClass);
#elif SERVER_IS_12 || SERVER_IS_13
        set => PlayerRoleManager?.ServerSetRole(value.Value, RoleChangeReason.RemoteAdmin);
#endif
    }

    public Team Team
    {
        get
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
            if (CharacterClassManager == null || CharacterClassManager.klasy == null)
                return Team.RIP;

            int cur = CharacterClassManager.curClass;
            if (cur >= 0 && cur < CharacterClassManager.klasy.Length)
                return CharacterClassManager.klasy[cur].team;
            return Team.RIP;
#elif SERVER_IS_9
            if (CharacterClassManager == null || CharacterClassManager.Classes == null)
                return Team.RIP;

            IEnumerable<Role> roles = CharacterClassManager.Classes.Where(c => c.roleId == CharacterClassManager.CurClass);
            if (roles.Count() > 0)
                return roles.First().team;
            return Team.RIP;
#elif SERVER_IS_10 || SERVER_IS_11
            if (CharacterClassManager?.CurRole == null)
                return Team.RIP;
            return CharacterClassManager.CurRole.team;
#elif SERVER_IS_12 || SERVER_IS_13
            return PlayerRoleManager?.CurrentRole != null ? PlayerRoleManager.CurrentRole.Team : Team.Dead;
#endif
        }
    }

    public int MaxHP
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        get => PlayerStats != null ? PlayerStats.maxHP : 0;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        get => PlayerStats != null ? (int)PlayerStats.GetModule<HealthStat>().MaxValue : 0;
#endif
    }

    #endregion

    #region Actions

    public void SendConsoleMessage(string text, string color = "green")
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7
        if (Connection != null && CharacterClassManager != null)
            CharacterClassManager.CallTargetConsolePrint(Connection, text, color);
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        if (Connection != null && CharacterClassManager != null)
            CharacterClassManager.TargetConsolePrint(Connection, text, color);
#elif SERVER_IS_12 || SERVER_IS_13
        ReferenceHub?.gameConsoleTransmission?.SendToClient(text, color);
#endif
    }

    public void Heal() =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        PlayerStats?.SetHPAmount(MaxHP);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        PlayerStats?.GetModule<HealthStat>().ServerHeal(MaxHP);
#endif

    public void SetHP(int amount) =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        PlayerStats?.SetHPAmount(amount);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        PlayerStats.GetModule<HealthStat>().CurValue = amount;
#endif

    public void Hurt(float amount, DamageType damageType = null, Player attacker = null)
    {
        if (damageType == null)
            damageType = DamageType.None;
#if SERVER_IS_5
        if (attacker == null)
            attacker = this;
        PlayerStats?.HurtPlayer(new PlayerStats.HitInfo(amount, Id.ToString(), damageType.Value), GameObject);
#elif SERVER_IS_6
        if (attacker == null)
            attacker = this;
        PlayerStats?.HurtPlayer(new PlayerStats.HitInfo(amount, attacker.Nickname, damageType.Value, attacker.Id), GameObject);
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        if (attacker == null)
            attacker = this;
        PlayerStats?.HurtPlayer(new PlayerStats.HitInfo(amount, attacker.Nickname, damageType.Value, attacker.Id), GameObject);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        PlayerStats?.DealDamage(damageType.ToHandler(amount, attacker?.ReferenceHub));
#endif
    }

    public void Kill(DamageType damageType = null)
    {
        if (damageType == null)
            damageType = DamageType.None;
#if SERVER_IS_5
        PlayerStats?.HurtPlayer(new PlayerStats.HitInfo(99999f, Id.ToString(), damageType.Value), GameObject);
#elif SERVER_IS_6
        PlayerStats?.HurtPlayer(new PlayerStats.HitInfo(99999f, Nickname, damageType.Value, Id), GameObject);
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        PlayerStats?.HurtPlayer(new PlayerStats.HitInfo(99999f, Nickname, damageType.Value, Id), GameObject);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        PlayerStats?.DealDamage(damageType.ToHandler(-1f));
#endif
    }

    public void Hurt(float amount, string customReason, Player attacker = null)
    {
#if SERVER_IS_5
        PlayerStats?.HurtPlayer(new PlayerStats.HitInfo(amount, Id.ToString(), customReason), GameObject);
#elif SERVER_IS_6
        if (attacker == null)
            attacker = this;
        PlayerStats?.HurtPlayer(new PlayerStats.HitInfo(amount, attacker.Nickname, customReason, attacker.Id), GameObject);
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        Hurt(amount, DamageType.None, attacker);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        PlayerStats?.DealDamage(new CustomReasonDamageHandler(customReason, amount));
#endif
    }

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public void Hurt(DamageHandlerBase damageHandler) => PlayerStats?.DealDamage(damageHandler);
#endif

    public void Kill(string customReason)
    {
#if SERVER_IS_5
        PlayerStats?.HurtPlayer(new PlayerStats.HitInfo(99999f, Id.ToString(), customReason), GameObject);
#elif SERVER_IS_6
        PlayerStats?.HurtPlayer(new PlayerStats.HitInfo(99999f, Nickname, customReason, Id), GameObject);
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        Kill(DamageType.None);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        PlayerStats?.DealDamage(new CustomReasonDamageHandler(customReason, -1f));
#endif
    }

    public void Ban(string reason, int duration, Player issuer = null)
    {
#if SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        if (issuer == null)
            issuer = Player.List.Where(p => p.IsHost).FirstOrDefault();
#endif
#if SERVER_IS_5 || SERVER_IS_6
        PlayerManager.localPlayer.GetComponent<BanPlayer>().BanUser(GameObject, duration, reason);
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        PlayerManager.localPlayer.GetComponent<BanPlayer>().BanUser(GameObject, duration, reason, issuer?.Nickname ?? "Server");
#elif SERVER_IS_12 || SERVER_IS_13
        if (issuer == null)
            BanPlayer.BanUser(ReferenceHub, reason, duration);
        else
            BanPlayer.BanUser(ReferenceHub, issuer.ReferenceHub, reason, duration);
#endif
    }

    public void Kick(string reason)
    {
#if SERVER_IS_12 || SERVER_IS_13
        ServerConsole.Disconnect(GameObject, reason);
#else
        Connection?.Disconnect();
#endif
    }

    /*public void Explode(bool inWarhead = true) => PlayerStats.Explode(inWarhead);*/

    #endregion

    public static Player Get(GameObject go)
    {
        if (Dictionary.TryGetValue(go, out Player player))
            return player;

        player = new Player(go);
        Dictionary[go] = player;
        IdsCache[player.Id] = player;
        UserIdsCache[player.UserId] = player;

        return player;
    }

    public static Player Get(int id) => IdsCache.TryGetValue(id, out Player player) ? player : null;

    public static Player Get(string userId) => UserIdsCache.TryGetValue(userId, out Player player) ? player : null;

    public static void Remove(GameObject go)
    {
        if (!Dictionary.TryGetValue(go, out Player player))
            return;

        Dictionary.Remove(go);
        UserIdsCache.Remove(player.UserId);
        IdsCache.Remove(player.Id);
    }

    public static void Initialize()
    {
        Dictionary.Clear();
        UserIdsCache.Clear();
        IdsCache.Clear();
    }
}
