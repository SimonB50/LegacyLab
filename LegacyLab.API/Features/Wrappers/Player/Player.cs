using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

#if SERVER_GE_10
using Hints;

#endif
#if SERVER_GE_11
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Attachments;

using PlayerStatsSystem;

#endif
using LegacyLab.API.Enums;
using LegacyLab.API.Features.Hud;
using LegacyLab.API.Features.Store;

using RemoteAdmin;

#if SERVER_GE_12
using PlayerRoles;
using PlayerRoles.FirstPersonControl;

#endif

using UnityEngine;

#if SERVER_LE_8
using UnityEngine.Networking;

#elif SERVER_GE_9
using LegacyLab.API.Features.Pools;
using Mirror;
#endif

namespace LegacyLab.API.Features.Wrappers;

public partial class Player
{
#if SERVER_GE_9
    private static readonly MethodInfo SendSpawnMessageMethod =
        typeof(NetworkServer).GetMethod("SendSpawnMessage", BindingFlags.NonPublic | BindingFlags.Static);
#endif

#if SERVER_LE_6
    private bool _isGodModeEnabled;
    private bool _isBypassModeEnabled;
#endif
#if SERVER_LE_8
    private bool _isNoclipEnabled;
#endif
#if SERVER_LE_9
    private string _customInfo = string.Empty;
#endif

    private static int _activeVisibilityOverridesCount;

    private readonly HashSet<int> _hiddenFromPlayerIds = new();

    private readonly Dictionary<int, Enums.RoleType> _fakeRoles = new();

    private readonly Dictionary<int, string> _fakeNicknames = new();

    private readonly Dictionary<int, string> _fakeCustomInfos = new();

    private readonly Dictionary<int, KeyValuePair<string, string>> _fakeBadges = new();

    private readonly Dictionary<int, Vector3> _fakeScales = new();

    private bool _isHiddenFromAll;

    internal static bool HasVisibilityOverrides => _activeVisibilityOverridesCount > 0;

    public GameObject GameObject { get; }

    #region Cache

    private static Dictionary<GameObject, Player> Dictionary { get; } = new();

    private static Dictionary<string, Player> UserIdsCache { get; } = new();

    private static Dictionary<int, Player> IdsCache { get; } = new();

    public static IEnumerable<Player> List => Dictionary.Values;

    internal static int Count => Dictionary.Count;

    #endregion

    #region Components

    private CharacterClassManager _characterClassManager;

    public CharacterClassManager CharacterClassManager => _characterClassManager ?? (_characterClassManager = GameObject.GetComponent<CharacterClassManager>());

    private PlayerStats _playerStats;

    public PlayerStats PlayerStats => _playerStats ?? (_playerStats = GameObject.GetComponent<PlayerStats>());

    private Inventory _inventory;

    public Inventory Inventory => _inventory ?? (_inventory = GameObject.GetComponent<Inventory>());

    private ServerRoles _serverRoles;

    public ServerRoles ServerRoles => _serverRoles ?? (_serverRoles = GameObject.GetComponent<ServerRoles>());

    private QueryProcessor _queryProcessor;

    public QueryProcessor QueryProcessor => _queryProcessor ?? (_queryProcessor = GameObject.GetComponent<QueryProcessor>());

    private NicknameSync _nicknameSync;

    public NicknameSync NicknameSync => _nicknameSync ?? (_nicknameSync = GameObject.GetComponent<NicknameSync>());

    private NetworkIdentity _networkIdentity;

    public NetworkIdentity NetworkIdentity => _networkIdentity ?? (_networkIdentity = GameObject.GetComponent<NetworkIdentity>());

#if SERVER_LE_10
    private AmmoBox _ammoBox;

    public AmmoBox AmmoBox => _ammoBox ?? (_ammoBox = GameObject.GetComponent<AmmoBox>());
#elif SERVER_GE_11
    private ReferenceHub _referenceHub;

    public ReferenceHub ReferenceHub => _referenceHub ?? (_referenceHub = GameObject.GetComponent<ReferenceHub>());
#endif

#if SERVER_GE_12
    private PlayerRoleManager _playerRoleManager;

    public PlayerRoleManager PlayerRoleManager => _playerRoleManager ?? (_playerRoleManager = GameObject.GetComponent<PlayerRoleManager>());
#endif

#if SERVER_GE_8
    private global::Broadcast _broadcast;

    public global::Broadcast BroadcastComponent => _broadcast ?? (_broadcast = GameObject.GetComponent<global::Broadcast>());
#endif

#if SERVER_LE_9
    private PlyMovementSync _movementSync;

    public PlyMovementSync MovementSync => _movementSync ?? (_movementSync = GameObject.GetComponent<PlyMovementSync>());
#elif SERVER_GE_10 && SERVER_LE_11
    private PlayerMovementSync _movementSync;

    public PlayerMovementSync MovementSync => _movementSync ?? (_movementSync = GameObject.GetComponent<PlayerMovementSync>());
#elif SERVER_GE_12
    public FirstPersonMovementModule MovementSync => PlayerRoleManager?.CurrentRole is IFpcRole fpcRole ? fpcRole.FpcModule : null;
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
#elif SERVER_GE_6 && SERVER_LE_11
        QueryProcessor != null ? QueryProcessor.PlayerId : -1;
#elif SERVER_GE_12
        ReferenceHub != null ? ReferenceHub.PlayerId : -1;
#endif

    public string UserId =>
#if SERVER_LE_8
        CharacterClassManager != null ? CharacterClassManager.SteamId : string.Empty;
#elif SERVER_GE_9 && SERVER_LE_12
        CharacterClassManager != null ? CharacterClassManager.UserId : string.Empty;
#elif SERVER_IS_13
        ReferenceHub?.authManager != null ? ReferenceHub.authManager.UserId : string.Empty;
#endif

    public bool IsHost => GameObject != null && (GameObject.name == "Host" || (NetworkIdentity != null && NetworkIdentity.isLocalPlayer));

    public string Nickname =>
#if SERVER_LE_8
        NicknameSync != null ? NicknameSync.myNick : string.Empty;
#elif SERVER_GE_9
        NicknameSync != null ? NicknameSync.MyNick : string.Empty;
#endif

    /// <summary>
    /// Gets the log name needed for command senders.
    /// </summary>
    public string LogName => IsHost ? "SERVER CONSOLE" : $"{Nickname} ({UserId})";

    public NetworkConnection Connection => NetworkIdentity != null ? NetworkIdentity.connectionToClient : null;

    public string IpAddress =>
#if SERVER_LE_12
        Connection != null ? Connection.address : string.Empty;
#elif SERVER_IS_13
        Connection is NetworkConnectionToClient conn ? conn.address : string.Empty;
#endif

    public bool IsVerified =>
#if SERVER_LE_11
        CharacterClassManager != null && CharacterClassManager.IsVerified;
#elif SERVER_IS_12
        CharacterClassManager != null && CharacterClassManager.InstanceMode != ClientInstanceMode.Unverified;
#elif SERVER_IS_13
        ReferenceHub?.authManager != null && ReferenceHub.authManager.InstanceMode != CentralAuth.ClientInstanceMode.Unverified;
#endif

    /// <summary>
    /// Gets the <see cref="DataStore"/> associated with the player, or creates a new one if it doesn't exist.
    /// </summary>
    /// <typeparam name="TStore">The type of the <see cref="DataStore"/>.</typeparam>
    /// <returns>The <see cref="DataStore"/> associated with the player.</returns>
    public TStore GetDataStore<TStore>()
        where TStore : DataStore
    {
        return DataStore.GetOrAdd<TStore>(this);
    }

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    /// <summary>
    /// Gets the stats module.
    /// </summary>
    /// <typeparam name="T">The type of the stat module.</typeparam>
    /// <returns>The stat module.</returns>
    public T GetStatModule<T>()
        where T : StatBase => ReferenceHub.playerStats.GetModule<T>();
#endif

    public bool IsMuted
    {
        get
        {
#if SERVER_LE_6
            return Events.Patches.Player.MutePatch.IsMuted(this);
#elif SERVER_GE_7 && SERVER_LE_10
            return CharacterClassManager != null && CharacterClassManager.NetworkMuted;
#elif SERVER_IS_11
            return ReferenceHub?.dissonanceUserSetup != null && ReferenceHub.dissonanceUserSetup.AdministrativelyMuted;
#elif SERVER_GE_12
            return ReferenceHub != null && (VoiceChat.VoiceChatMutes.GetFlags(ReferenceHub) & VoiceChat.VcMuteFlags.LocalRegular) != VoiceChat.VcMuteFlags.None;
#endif
        }

        set
        {
            if (value)
            {
                Mute(isIntercom: false, isPersistent: false);
            }
            else
            {
                Unmute(isIntercom: false, isPersistent: false);
            }
        }
    }

    public bool IsIntercomMuted
    {
        get
        {
#if SERVER_LE_6
            return Events.Patches.Player.MutePatch.IsIntercomMuted(this);
#elif SERVER_GE_7 && SERVER_LE_11
            return CharacterClassManager != null && CharacterClassManager.NetworkIntercomMuted;
#elif SERVER_GE_12
            return ReferenceHub != null && (VoiceChat.VoiceChatMutes.GetFlags(ReferenceHub) & VoiceChat.VcMuteFlags.LocalIntercom) != VoiceChat.VcMuteFlags.None;
#endif
        }

        set
        {
            if (value)
            {
                Mute(isIntercom: true, isPersistent: false);
            }
            else
            {
                Unmute(isIntercom: true, isPersistent: false);
            }
        }
    }

    public Enums.RoleType RoleType
    {
#if SERVER_LE_8
        get => CharacterClassManager != null ? Enums.RoleType.Of(CharacterClassManager.curClass) : Enums.RoleType.None;
#elif SERVER_GE_9 && SERVER_LE_11
        get => CharacterClassManager != null ? Enums.RoleType.Of(CharacterClassManager.CurClass) : Enums.RoleType.None;
#elif SERVER_GE_12
        get => PlayerRoleManager != null ? Enums.RoleType.Of(PlayerRoleManager.CurrentRole.RoleTypeId) : Enums.RoleType.None;
#endif
#if SERVER_LE_10
        set => CharacterClassManager?.SetPlayersClass(value.Value, GameObject);
#elif SERVER_IS_11
        set => CharacterClassManager?.SetPlayersClass(value.Value, GameObject, CharacterClassManager.SpawnReason.ForceClass);
#elif SERVER_GE_12
        set => PlayerRoleManager?.ServerSetRole(value.Value, RoleChangeReason.RemoteAdmin);
#endif
    }

#if SERVER_IS_12 || SERVER_IS_13
    /// <summary>
    /// Gets the player's current <see cref="PlayerRoleBase"/>.
    /// </summary>
    public PlayerRoleBase RoleBase => ReferenceHub.roleManager.CurrentRole;
#endif

    public Enums.Team Team
    {
        get
        {
#if SERVER_LE_8
            if (CharacterClassManager == null || CharacterClassManager.klasy == null)
                return Enums.Team.Dead;

            int cur = CharacterClassManager.curClass;
            if (cur >= 0 && cur < CharacterClassManager.klasy.Length)
                return Enums.Team.Of(CharacterClassManager.klasy[cur].team);
            return Enums.Team.Dead;
#elif SERVER_IS_9
            if (CharacterClassManager == null || CharacterClassManager.Classes == null)
                return Enums.Team.Dead;

            for (int i = 0; i < CharacterClassManager.Classes.Length; i++)
            {
                if (CharacterClassManager.Classes[i].roleId == CharacterClassManager.CurClass)
                    return Enums.Team.Of(CharacterClassManager.Classes[i].team);
            }

            return Enums.Team.Dead;
#elif SERVER_GE_10 && SERVER_LE_11
            if (CharacterClassManager?.CurRole == null)
                return Enums.Team.Dead;
            return Enums.Team.Of(CharacterClassManager.CurRole.team);
#elif SERVER_GE_12
            return PlayerRoleManager?.CurrentRole != null ? Enums.Team.Of(PlayerRoleManager.CurrentRole.Team) : Enums.Team.Dead;
#endif
        }
    }

    public int MaxHP
    {
#if SERVER_LE_10
        get => PlayerStats != null ? PlayerStats.maxHP : 0;
#elif SERVER_GE_11
        get => PlayerStats != null ? (int)PlayerStats.GetModule<HealthStat>().MaxValue : 0;
#endif
    }

    public float Health
    {
        get
        {
#if SERVER_LE_9
            return PlayerStats != null ? PlayerStats.health : 0f;
#elif SERVER_IS_10
            return PlayerStats != null ? PlayerStats.Health : 0f;
#elif SERVER_GE_11
            return PlayerStats != null ? PlayerStats.GetModule<HealthStat>().CurValue : 0f;
#endif
        }

        set
        {
#if SERVER_LE_10
            PlayerStats?.SetHPAmount(Mathf.RoundToInt(value));
#elif SERVER_GE_11
            if (PlayerStats != null)
                PlayerStats.GetModule<HealthStat>().CurValue = value;
#endif
        }
    }

    public bool IsAlive => Team != Enums.Team.Dead;

    public bool IsDead => !IsAlive;

#if SERVER_LE_10
    private Handcuffs _handcuffs;

    private Handcuffs HandcuffsComponent => _handcuffs ?? (_handcuffs = GameObject != null ? GameObject.GetComponent<Handcuffs>() : null);
#endif

    /// <summary>
    /// Gets the player who handcuffed this player, or <see langword="null"/> if they are free, the cuffer left, or an
    /// admin cuffed them (see <see cref="IsCuffed"/>).
    /// </summary>
    public Player Cuffer
    {
        get
        {
            if (GameObject == null)
                return null;

#if SERVER_LE_8
            foreach (Player player in List)
            {
                Handcuffs handcuffs = player.HandcuffsComponent;
                if (handcuffs != null && handcuffs.cuffTarget == GameObject)
                    return player;
            }

            return null;
#elif SERVER_LE_10
            Handcuffs handcuffs = HandcuffsComponent;
            return handcuffs != null && handcuffs.CufferId > 0 ? Get(handcuffs.CufferId) : null;
#else
            if (NetworkIdentity == null)
                return null;

            foreach (InventorySystem.Disarming.DisarmedPlayers.DisarmedEntry entry in InventorySystem.Disarming.DisarmedPlayers.Entries)
            {
                if (entry.DisarmedPlayer == NetworkIdentity.netId)
                    return ReferenceHub.TryGetHubNetID(entry.Disarmer, out ReferenceHub cuffer) ? Get(cuffer) : null;
            }

            return null;
#endif
        }
    }

    /// <summary>
    /// Gets a value indicating whether this player is handcuffed, including admin cuffs without a cuffer
    /// (v10 <c>ForceCuff</c>, v11+ RA <c>disarm</c>).
    /// </summary>
    public bool IsCuffed
    {
        get
        {
            if (GameObject == null)
                return false;

#if SERVER_LE_8
            return Cuffer != null;
#elif SERVER_IS_9
            Handcuffs handcuffs = HandcuffsComponent;
            return handcuffs != null && handcuffs.CufferId > 0;
#elif SERVER_IS_10
            Handcuffs handcuffs = HandcuffsComponent;
            return handcuffs != null && (handcuffs.CufferId > 0 || handcuffs.ForceCuff);
#else
            return ReferenceHub != null && InventorySystem.Disarming.DisarmedPlayers.IsDisarmed(ReferenceHub.inventory);
#endif
        }
    }

    /// <summary>
    /// Gets the player this spectator is watching, as last reported by their client, or <see langword="null"/>.
    /// Always <see langword="null"/> before v11: older servers are never told who a spectator watches.
    /// </summary>
    public Player SpectatedPlayer
    {
        get
        {
#if SERVER_IS_11
            if (ReferenceHub == null || ReferenceHub.spectatorManager == null)
                return null;

            return Get(ReferenceHub.spectatorManager.CurrentSpectatedPlayer);
#elif SERVER_GE_12
            if (ReferenceHub == null || ReferenceHub.roleManager.CurrentRole is not PlayerRoles.Spectating.SpectatorRole spectator)
                return null;

            return ReferenceHub.TryGetHubNetID(spectator.SyncedSpectatedNetId, out ReferenceHub target) ? Get(target) : null;
#else
            return null;
#endif
        }
    }

    public bool IsScp => Team == Enums.Team.SCPs;

    public bool IsTutorial => RoleType == Enums.RoleType.Tutorial;

    public bool IsFoundationForces => Team == Enums.Team.FoundationForces;

    public bool IsMtf => IsFoundationForces;

    public bool IsChaos => Team == Enums.Team.ChaosInsurgency;

    public bool IsHuman => IsAlive && !IsScp && !IsTutorial;

    public Vector3 Position
    {
        get
        {
            if (GameObject == null)
                return Vector3.zero;

#if SERVER_LE_8
            return MovementSync != null ? MovementSync.position : GameObject.transform.position;
#elif SERVER_IS_9
            return MovementSync != null ? MovementSync.RealModelPosition : GameObject.transform.position;
#elif SERVER_GE_10 && SERVER_LE_11
            return MovementSync != null ? MovementSync.GetRealPosition() : GameObject.transform.position;
#elif SERVER_GE_12
            return GameObject.transform.position;
#endif
        }

        set
        {
            if (GameObject == null)
                return;

#if SERVER_IS_5
            GameObject.transform.position = value;
            if (MovementSync != null)
            {
                MovementSync.Networkposition = value;
                if (MovementSync.speedhack != null)
                {
                    MovementSync.speedhack.prevPos = value;
                    MovementSync.speedhack.distanceTraveled = 0f;
                }

                if (CharacterClassManager != null)
                    CharacterClassManager.deathPosition = value;

                MovementSync.CallRpcMoveBack(value);
            }
#elif SERVER_GE_6 && SERVER_LE_8
            MovementSync?.SetPosition(value);
#elif SERVER_GE_9 && SERVER_LE_10
            if (MovementSync != null)
                MovementSync.OverridePosition(value, MovementSync.Rotations.y, false);
#elif SERVER_IS_11
            MovementSync?.OverridePosition(value, null, false);
#elif SERVER_GE_12
            if (ReferenceHub != null)
                FpcExtensionMethods.TryOverridePosition(ReferenceHub, value, Vector3.zero);
#endif
        }
    }

    public Quaternion Rotation
    {
        get
        {
            if (GameObject == null)
                return Quaternion.identity;

#if SERVER_LE_8
            return MovementSync != null
                ? Quaternion.Euler(MovementSync.rotX, MovementSync.rotation, 0f)
                : GameObject.transform.rotation;
#elif SERVER_GE_9 && SERVER_LE_11
            return MovementSync != null
                ? Quaternion.Euler(MovementSync.Rotations.x, MovementSync.Rotations.y, 0f)
                : GameObject.transform.rotation;
#elif SERVER_GE_12
            return ReferenceHub?.PlayerCameraReference != null
                ? ReferenceHub.PlayerCameraReference.rotation
                : GameObject.transform.rotation;
#endif
        }

        set
        {
            if (GameObject == null)
                return;

            Vector3 euler = value.eulerAngles;
#if SERVER_IS_5
            GameObject.transform.rotation = Quaternion.Euler(0f, euler.y, 0f);
            if (MovementSync != null)
            {
                MovementSync.Networkrotation = euler.y;
                MovementSync.NetworkrotX = euler.x;
            }
#elif SERVER_GE_6 && SERVER_LE_8
            MovementSync?.SetRotation(euler.y);
#elif SERVER_IS_9
            if (MovementSync != null)
            {
                MovementSync.NetworkRotations = new Vector2(euler.x, euler.y);
                if (Connection != null)
                    MovementSync.TargetSetRotation(Connection, euler.y);
            }
#elif SERVER_IS_10
            if (MovementSync != null)
            {
                MovementSync.Rotations = new Vector2(euler.x, euler.y);
                if (Connection != null)
                    MovementSync.TargetSetRotation(Connection, euler.y);
            }
#elif SERVER_IS_11
            MovementSync?.ForceRotation(new PlayerMovementSync.PlayerRotation(euler.x, euler.y));
#elif SERVER_GE_12
            if (ReferenceHub != null)
            {
                float deltaY = euler.y - GameObject.transform.eulerAngles.y;
                FpcExtensionMethods.TryOverridePosition(ReferenceHub, Position, new Vector3(0f, deltaY, 0f));
            }
#endif
        }
    }

    public Vector3 Scale
    {
        get
        {
            return GameObject != null ? GameObject.transform.localScale : Vector3.one;
        }

        set
        {
            if (GameObject == null || GameObject.transform.localScale == value)
                return;

            GameObject.transform.localScale = value;

#if SERVER_GE_9
            if (NetworkServer.active && NetworkIdentity != null && SendSpawnMessageMethod != null)
            {
                foreach (Player target in List)
                {
                    if (target?.Connection != null)
                        SendSpawnMessageMethod.Invoke(null, new object[] { NetworkIdentity, target.Connection });
                }
            }
#endif
        }
    }

    public float PositionX => Position.x;

    public float PositionY => Position.y;

    public float PositionZ => Position.z;

    public Room Room => Room.GetByPosition(Position);

    public ZoneType Zone => Room?.Zone ?? Map.GetZone(Position);

    public float ScaleX => Scale.x;

    public float ScaleY => Scale.y;

    public float ScaleZ => Scale.z;

    public bool IsGodModeEnabled
    {
        get
        {
#if SERVER_LE_6
            return _isGodModeEnabled;
#elif SERVER_GE_7
            return CharacterClassManager != null && CharacterClassManager.GodMode;
#endif
        }

        set
        {
#if SERVER_LE_6
            _isGodModeEnabled = value;
#elif SERVER_GE_7
            if (CharacterClassManager != null)
                CharacterClassManager.GodMode = value;
#endif
        }
    }

    public bool IsBypassModeEnabled
    {
        get
        {
#if SERVER_LE_6
            return _isBypassModeEnabled;
#elif SERVER_GE_7
            return ServerRoles != null && ServerRoles.BypassMode;
#endif
        }

        set
        {
#if SERVER_LE_6
            _isBypassModeEnabled = value;
#elif SERVER_GE_7
            if (ServerRoles != null)
                ServerRoles.BypassMode = value;
#endif
        }
    }

    public bool IsNoclipEnabled
    {
        get
        {
#if SERVER_LE_8
            return _isNoclipEnabled;
#elif SERVER_GE_9 && SERVER_LE_11
            return CharacterClassManager != null && CharacterClassManager.NoclipEnabled;
#elif SERVER_GE_12
            return PlayerStats != null && PlayerStats.GetModule<AdminFlagsStat>().HasFlag(AdminFlags.Noclip);
#endif
        }

        set
        {
#if SERVER_LE_8
            _isNoclipEnabled = value;
#elif SERVER_GE_9 && SERVER_LE_11
            if (ServerRoles != null && value)
                ServerRoles.NoclipReady = true;
            CharacterClassManager?.SetNoclip(value);
#elif SERVER_GE_12
            if (ReferenceHub != null && value && !FpcNoclip.IsPermitted(ReferenceHub))
                FpcNoclip.PermitPlayer(ReferenceHub);
            PlayerStats?.GetModule<AdminFlagsStat>().SetFlag(AdminFlags.Noclip, value);
#endif
        }
    }

    public string DisplayNickname
    {
        get
        {
#if SERVER_LE_9
            return Nickname;
#elif SERVER_GE_10
            return NicknameSync != null && !string.IsNullOrEmpty(NicknameSync.DisplayName)
                ? NicknameSync.DisplayName
                : Nickname;
#endif
        }

        set
        {
            if (NicknameSync == null)
                return;

            _fakeNicknames.Clear();
#if SERVER_LE_8
            NicknameSync.NetworkmyNick = value ?? string.Empty;
            RefreshActiveFakeStates(NicknameSync);
#elif SERVER_IS_9
            NicknameSync.MyNick = value ?? string.Empty;
            RefreshActiveFakeStates(NicknameSync);
#elif SERVER_GE_10
            NicknameSync.DisplayName = value;
            RefreshActiveFakeStates(NicknameSync);
#endif
        }
    }

    public string FakeNickname => _fakeNicknames.Values.FirstOrDefault(v => !string.IsNullOrEmpty(v));

    public string GetFakeNickname(Player observer = null)
    {
        if (observer != null && _fakeNicknames.TryGetValue(observer.Id, out string observerFake) && !string.IsNullOrEmpty(observerFake))
            return observerFake;

        return FakeNickname;
    }

    public string RemoteAdminNickname => GetRemoteAdminNickname(null);

    public string GetRemoteAdminNickname(Player observer = null)
    {
        string mainNick = Nickname;
        string fakeNick = GetFakeNickname(observer);
        return !string.IsNullOrEmpty(fakeNick) && fakeNick != mainNick
            ? $"{mainNick} ({fakeNick})"
            : mainNick;
    }

    public string CustomInfo
    {
        get
        {
#if SERVER_LE_9
            return _customInfo;
#elif SERVER_GE_10
            return NicknameSync != null ? NicknameSync.CustomPlayerInfo : string.Empty;
#endif
        }

        set
        {
            _fakeCustomInfos.Clear();
#if SERVER_LE_9
            _customInfo = value ?? string.Empty;
#elif SERVER_GE_10
            if (NicknameSync != null)
            {
                NicknameSync.CustomPlayerInfo = value;
                RefreshActiveFakeStates(NicknameSync);
            }
#endif
        }
    }

    public string BadgeText
    {
        get
        {
            return ServerRoles != null ? ServerRoles.MyText : string.Empty;
        }

        set
        {
            if (ServerRoles == null)
                return;

            _fakeBadges.Clear();
            string text = value ?? string.Empty;
            if (!string.IsNullOrEmpty(text) && (string.IsNullOrEmpty(ServerRoles.MyColor) || ServerRoles.MyColor == "default"))
                ServerRoles.SetColor("silver");
            else if (string.IsNullOrEmpty(text))
                ServerRoles.SetColor("default");

            ServerRoles.SetText(text);
            RefreshActiveFakeStates(ServerRoles);
        }
    }

    public string BadgeColor
    {
        get
        {
            return ServerRoles != null ? ServerRoles.MyColor : string.Empty;
        }

        set
        {
            if (ServerRoles == null)
                return;

            _fakeBadges.Clear();
            ServerRoles.SetColor(string.IsNullOrEmpty(value) ? "default" : value);
            RefreshActiveFakeStates(ServerRoles);
        }
    }

    public List<Item> Items
    {
        get
        {
            List<Item> result = new();
            if (Inventory == null)
                return result;

#if SERVER_LE_10
            for (int i = 0; i < Inventory.items.Count; i++)
                result.Add(new Item(this, Inventory.items[i]));
#elif SERVER_GE_11
            foreach (ItemBase itemBase in Inventory.UserInventory.Items.Values)
            {
                if (itemBase != null)
                    result.Add(new Item(this, itemBase));
            }
#endif
            return result;
        }
    }

    public int ItemCount =>
#if SERVER_LE_10
        Inventory != null ? Inventory.items.Count : 0;
#elif SERVER_GE_11
        Inventory != null ? Inventory.UserInventory.Items.Count : 0;
#endif

    public bool IsInventoryFull => ItemCount >= 8;

    public Item CurrentItem
    {
        get
        {
            if (Inventory == null)
                return null;

#if SERVER_LE_10
            if (Inventory.curItem == Enums.ItemType.None.Value)
                return null;

            for (int i = 0; i < Inventory.items.Count; i++)
            {
                if (Inventory.items[i].uniq == Inventory.itemUniq && Inventory.items[i].id == Inventory.curItem)
                    return new Item(this, Inventory.items[i]);
            }

            for (int i = 0; i < Inventory.items.Count; i++)
            {
                if (Inventory.items[i].id == Inventory.curItem)
                    return new Item(this, Inventory.items[i]);
            }

            return null;
#elif SERVER_GE_11
            ushort serial = Inventory.CurItem.SerialNumber;
            if (serial == 0)
                return null;

            return Inventory.UserInventory.Items.TryGetValue(serial, out ItemBase itemBase) && itemBase != null
                ? new Item(this, itemBase)
                : null;
#endif
        }

        set
        {
            if (value == null)
                CurrentItemType = Enums.ItemType.None;
            else
                value.Equip();
        }
    }

    public Enums.ItemType CurrentItemType
    {
        get
        {
            if (Inventory == null)
                return Enums.ItemType.None;

#if SERVER_LE_10
            return Enums.ItemType.Of(Inventory.curItem);
#elif SERVER_GE_11
            return Enums.ItemType.Of(Inventory.GetSelectedItemType());
#endif
        }

        set
        {
            if (Inventory == null)
                return;

            if (value == null || value == Enums.ItemType.None)
            {
#if SERVER_LE_10
                Inventory.SetCurItem(Enums.ItemType.None.Value);
#elif SERVER_GE_11
                Inventory.ServerSelectItem(0);
#endif
                return;
            }

#if SERVER_LE_10
            for (int i = 0; i < Inventory.items.Count; i++)
            {
                if (Inventory.items[i].id == value.Value)
                {
                    Inventory.NetworkitemUniq = Inventory.items[i].uniq;
                    Inventory.SetCurItem(value.Value);
                    return;
                }
            }
#elif SERVER_GE_11
            foreach (ItemBase itemBase in Inventory.UserInventory.Items.Values)
            {
                if (itemBase != null && itemBase.ItemTypeId == value.Value)
                {
                    SelectInventoryItem(itemBase.ItemSerial);
                    return;
                }
            }
#endif
        }
    }

#if SERVER_GE_11
    internal void SelectInventoryItem(ushort serial)
    {
        if (Inventory == null)
            return;

        if (serial != 0 && Inventory.SendItemsNextFrame)
        {
            Inventory.StartCoroutine(DelayedSelectInventoryItem(Inventory, serial));
            return;
        }

        Inventory.ServerSelectItem(serial);
    }

    private static System.Collections.IEnumerator DelayedSelectInventoryItem(Inventory inventory, ushort serial)
    {
        yield return null;
        yield return null;

        if (inventory != null)
            inventory.ServerSelectItem(serial);
    }
#endif

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    /// <summary>
    /// Drops all items and ammo from the player's inventory.
    /// </summary>
    public void DropEverything()
    {
        Inventory.ServerDropEverything();
    }
#endif

#endregion

    #region Actions

    public void SendConsoleMessage(string text, string color = "green")
    {
#if SERVER_LE_7
        if (Connection != null && CharacterClassManager != null)
            CharacterClassManager.CallTargetConsolePrint(Connection, text, color);
#elif SERVER_GE_8 && SERVER_LE_11
        if (Connection != null && CharacterClassManager != null)
            CharacterClassManager.TargetConsolePrint(Connection, text, color);
#elif SERVER_GE_12
        ReferenceHub?.gameConsoleTransmission?.SendToClient(text, color);
#endif
    }

    public void Heal() =>
#if SERVER_LE_10
        PlayerStats?.SetHPAmount(MaxHP);
#elif SERVER_GE_11
        PlayerStats?.GetModule<HealthStat>().ServerHeal(MaxHP);
#endif

    public void Heal(float amount)
    {
        if (amount <= 0f)
            return;

#if SERVER_LE_10
        Health = Mathf.Min(MaxHP, Health + amount);
#elif SERVER_GE_11
        PlayerStats?.GetModule<HealthStat>().ServerHeal(amount);
#endif
    }

    public void SetHP(int amount) =>
#if SERVER_LE_10
        PlayerStats?.SetHPAmount(amount);
#elif SERVER_GE_11
        PlayerStats.GetModule<HealthStat>().CurValue = amount;
#endif

    public void SetRole(Enums.RoleType roleType)
    {
        if (roleType != null)
            RoleType = roleType;
    }

    public void Teleport(Vector3 position) => Position = position;

    public void Teleport(float x, float y, float z) => Position = new Vector3(x, y, z);

    public void Teleport(Player target)
    {
        if (target != null)
            Position = target.Position;
    }

    public void Teleport(Door door)
    {
        if (door != null)
            Position = door.Position + Vector3.up;
    }

    public void Teleport(Room room)
    {
        if (room != null)
            Position = room.Position + Vector3.up;
    }

    public void Teleport(RelativePosition relativePosition) => Position = relativePosition.Position;

    public void TeleportTo(float x, float y, float z) => Position = new Vector3(x, y, z);

    public void TeleportTo(Player target)
    {
        if (target != null)
            TeleportTo(target.PositionX, target.PositionY, target.PositionZ);
    }

    public void TeleportTo(Door door)
    {
        if (door != null)
            TeleportTo(door.PositionX, door.PositionY + 1f, door.PositionZ);
    }

    public void TeleportTo(Room room)
    {
        if (room != null)
            TeleportTo(room.PositionX, room.PositionY + 1f, room.PositionZ);
    }

    public void TeleportTo(RelativePosition relativePosition) =>
        TeleportTo(relativePosition.PositionX, relativePosition.PositionY, relativePosition.PositionZ);

    public void SetRotation(Quaternion rotation) => Rotation = rotation;

    public void SetRotation(float horizontal) => Rotation = Quaternion.Euler(0f, horizontal, 0f);

    public void SetRotation(float vertical, float horizontal) => Rotation = Quaternion.Euler(vertical, horizontal, 0f);

    public void SetScale(Vector3 scale) => Scale = scale;

    public void SetScale(float uniformScale) => Scale = new Vector3(uniformScale, uniformScale, uniformScale);

    public void SetScale(float x, float y, float z) => Scale = new Vector3(x, y, z);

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
#elif SERVER_GE_7 && SERVER_LE_10
        if (attacker == null)
            attacker = this;
        PlayerStats?.HurtPlayer(new PlayerStats.HitInfo(amount, attacker.Nickname, damageType.Value, attacker.Id), GameObject);
#elif SERVER_GE_11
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
#elif SERVER_GE_7 && SERVER_LE_10
        PlayerStats?.HurtPlayer(new PlayerStats.HitInfo(99999f, Nickname, damageType.Value, Id), GameObject);
#elif SERVER_GE_11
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
#elif SERVER_GE_7 && SERVER_LE_10
        Hurt(amount, DamageType.None, attacker);
#elif SERVER_GE_11
        PlayerStats?.DealDamage(new CustomReasonDamageHandler(customReason, amount));
#endif
    }

#if SERVER_GE_11
    public void Hurt(DamageHandlerBase damageHandler) => PlayerStats?.DealDamage(damageHandler);
#endif

    public void Kill(string customReason)
    {
#if SERVER_IS_5
        PlayerStats?.HurtPlayer(new PlayerStats.HitInfo(99999f, Id.ToString(), customReason), GameObject);
#elif SERVER_IS_6
        PlayerStats?.HurtPlayer(new PlayerStats.HitInfo(99999f, Nickname, customReason, Id), GameObject);
#elif SERVER_GE_7 && SERVER_LE_10
        Kill(DamageType.None);
#elif SERVER_GE_11
        PlayerStats?.DealDamage(new CustomReasonDamageHandler(customReason, -1f));
#endif
    }

    public void Ban(string reason, int duration, Player issuer = null)
    {
#if SERVER_GE_7 && SERVER_LE_11
        if (issuer == null)
            issuer = Player.List.Where(p => p.IsHost).FirstOrDefault();
#endif
#if SERVER_LE_6
        PlayerManager.localPlayer.GetComponent<BanPlayer>().BanUser(GameObject, duration, reason);
#elif SERVER_GE_7 && SERVER_LE_11
        PlayerManager.localPlayer.GetComponent<BanPlayer>().BanUser(GameObject, duration, reason, issuer?.Nickname ?? "Server");
#elif SERVER_GE_12
        if (issuer == null)
            BanPlayer.BanUser(ReferenceHub, reason, duration);
        else
            BanPlayer.BanUser(ReferenceHub, issuer.ReferenceHub, reason, duration);
#endif
    }

    public void Kick(string reason)
    {
#if SERVER_GE_12
        Disconnect(reason);
#else
        Ban(reason, 0);
#endif
    }

    public void Disconnect(string reason)
    {
#if SERVER_GE_12
        ServerConsole.Disconnect(GameObject, reason);
#else
        Connection?.Disconnect();
#endif
    }

    public void Mute(bool isIntercom = false, bool isPersistent = true, Player issuer = null)
    {
        var ev = new Events.EventArgs.Player.PlayerMutingEventArgs(this, issuer, isIntercom);
        Events.PlayerEvents.OnPlayerMuting(ev);
        if (!ev.IsAllowed)
        {
            return;
        }

        Events.Patches.Player.MutePatch.CurrentIssuer = issuer;
        try
        {
#if SERVER_LE_6
            Events.Patches.Player.MutePatch.SetMuted(this, isIntercom, true, issuer);
#elif SERVER_GE_7 && SERVER_LE_9
            if (isIntercom)
            {
                if (CharacterClassManager != null)
                {
                    CharacterClassManager.NetworkIntercomMuted = true;
                }
            }
            else
            {
                CharacterClassManager?.SetMuted(true);
                if (isPersistent && !string.IsNullOrEmpty(UserId))
                {
                    MuteHandler.IssuePersistantMute(UserId);
                }
            }
#elif SERVER_IS_10
            if (isIntercom)
            {
                if (CharacterClassManager != null)
                {
                    CharacterClassManager.NetworkIntercomMuted = true;
                }
            }
            else
            {
                CharacterClassManager?.SetMuted(true);
                if (isPersistent && !string.IsNullOrEmpty(UserId))
                {
                    MuteHandler.IssuePersistentMute(UserId);
                }
            }
#elif SERVER_IS_11
            if (isIntercom)
            {
                if (CharacterClassManager != null)
                {
                    CharacterClassManager.NetworkIntercomMuted = true;
                }
            }
            else
            {
                if (ReferenceHub?.dissonanceUserSetup != null)
                {
                    ReferenceHub.dissonanceUserSetup.AdministrativelyMuted = true;
                }

                if (isPersistent && !string.IsNullOrEmpty(UserId))
                {
                    MuteHandler.IssuePersistentMute(UserId);
                }
            }
#elif SERVER_GE_12
            if (ReferenceHub != null)
            {
                if (isPersistent && !string.IsNullOrEmpty(UserId))
                {
                    VoiceChat.VoiceChatMutes.IssueLocalMute(UserId, isIntercom);
                }
                else
                {
                    var flag = isIntercom ? VoiceChat.VcMuteFlags.LocalIntercom : VoiceChat.VcMuteFlags.LocalRegular;
                    VoiceChat.VoiceChatMutes.SetFlags(ReferenceHub, VoiceChat.VoiceChatMutes.GetFlags(ReferenceHub) | flag);
                }
            }
#endif
        }
        finally
        {
            Events.Patches.Player.MutePatch.CurrentIssuer = null;
        }
    }

    public void Unmute(bool isIntercom = false, bool isPersistent = true, Player issuer = null)
    {
        var ev = new Events.EventArgs.Player.PlayerUnmutingEventArgs(this, issuer, isIntercom);
        Events.PlayerEvents.OnPlayerUnmuting(ev);
        if (!ev.IsAllowed)
        {
            return;
        }

        Events.Patches.Player.MutePatch.CurrentIssuer = issuer;
        try
        {
#if SERVER_LE_6
            Events.Patches.Player.MutePatch.SetMuted(this, isIntercom, false, issuer);
#elif SERVER_GE_7 && SERVER_LE_9
            if (isIntercom)
            {
                if (CharacterClassManager != null)
                {
                    CharacterClassManager.NetworkIntercomMuted = false;
                }
            }
            else
            {
                CharacterClassManager?.SetMuted(false);
                if (isPersistent && !string.IsNullOrEmpty(UserId))
                {
                    MuteHandler.RevokePersistantMute(UserId);
                }
            }
#elif SERVER_IS_10
            if (isIntercom)
            {
                if (CharacterClassManager != null)
                {
                    CharacterClassManager.NetworkIntercomMuted = false;
                }
            }
            else
            {
                CharacterClassManager?.SetMuted(false);
                if (isPersistent && !string.IsNullOrEmpty(UserId))
                {
                    MuteHandler.RevokePersistentMute(UserId);
                }
            }
#elif SERVER_IS_11
            if (isIntercom)
            {
                if (CharacterClassManager != null)
                {
                    CharacterClassManager.NetworkIntercomMuted = false;
                }
            }
            else
            {
                if (ReferenceHub?.dissonanceUserSetup != null)
                {
                    ReferenceHub.dissonanceUserSetup.AdministrativelyMuted = false;
                }

                if (isPersistent && !string.IsNullOrEmpty(UserId))
                {
                    MuteHandler.RevokePersistentMute(UserId);
                }
            }
#elif SERVER_GE_12
            if (ReferenceHub != null)
            {
                if (isPersistent && !string.IsNullOrEmpty(UserId))
                {
                    VoiceChat.VoiceChatMutes.RevokeLocalMute(UserId, isIntercom);
                }
                else
                {
                    var flag = isIntercom ? VoiceChat.VcMuteFlags.LocalIntercom : VoiceChat.VcMuteFlags.LocalRegular;
                    VoiceChat.VoiceChatMutes.SetFlags(ReferenceHub, VoiceChat.VoiceChatMutes.GetFlags(ReferenceHub) & ~flag);
                }
            }
#endif
        }
        finally
        {
            Events.Patches.Player.MutePatch.CurrentIssuer = null;
        }
    }

    /*public void Explode(bool inWarhead = true) => PlayerStats.Explode(inWarhead);*/

    #region Inventory & Ammo Actions

    public Item AddItem(Enums.ItemType itemType)
    {
        if (Inventory == null || itemType == null || itemType == Enums.ItemType.None)
            return null;

#if SERVER_LE_8
        int id = itemType.Value;
        if (id < 0 || Inventory.availableItems == null || id >= Inventory.availableItems.Length)
            return null;

        int beforeCount = Inventory.items.Count;
        Inventory.AddNewItem(id);
        if (Inventory.items.Count > beforeCount)
            return new Item(this, Inventory.items[Inventory.items.Count - 1]);
        return null;
#elif SERVER_GE_9 && SERVER_LE_10
        global::ItemType id = itemType.Value;
        if (id < global::ItemType.KeycardJanitor || Inventory.GetItemByID(id) == null)
            return null;

        int beforeCount = Inventory.items.Count;
        Inventory.AddNewItem(id);
        if (Inventory.items.Count > beforeCount)
            return new Item(this, Inventory.items[Inventory.items.Count - 1]);
        return null;
#elif SERVER_GE_11
        if (!InventoryItemLoader.AvailableItems.ContainsKey(itemType.Value))
            return null;

        ItemBase added = Inventory.ServerAddItem(itemType.Value);
        if (added is Firearm firearm)
        {
            if (ReferenceHub != null &&
                AttachmentsServerHandler.PlayerPreferences.TryGetValue(ReferenceHub, out Dictionary<global::ItemType, uint> prefs) &&
                prefs.TryGetValue(added.ItemTypeId, out uint prefCode))
            {
                firearm.ApplyAttachmentsCode(prefCode, true);
            }
            else
            {
                firearm.ApplyAttachmentsCode(0U, true);
            }

            FirearmStatusFlags flags = FirearmStatusFlags.MagazineInserted;
            if (firearm.HasAdvantageFlag(AttachmentDescriptiveAdvantages.Flashlight))
                flags |= FirearmStatusFlags.FlashlightEnabled;

            firearm.Status = new FirearmStatus(firearm.AmmoManagerModule.MaxAmmo, flags, firearm.GetCurrentAttachmentsCode());
        }

        return added != null ? new Item(this, added) : null;
#endif
    }

    public Item AddItem(Enums.ItemType itemType, int ammo)
    {
        Item item = AddItem(itemType);
        if (item != null && ammo >= 0)
            item.Ammo = ammo;
        return item;
    }

    public Item AddItem(Enums.ItemType itemType, int ammo, uint attachmentsCode)
    {
        Item item = AddItem(itemType);
        if (item != null)
        {
            item.SetAttachments(attachmentsCode);
            item.Ammo = ammo >= 0 ? ammo : item.MaxAmmo;
        }

        return item;
    }

    public Item AddItem(Enums.ItemType itemType, int ammo, int sight, int barrel, int other)
    {
        Item item = AddItem(itemType);
        if (item != null)
        {
            item.SetAttachments(sight, barrel, other);
            item.Ammo = ammo >= 0 ? ammo : item.MaxAmmo;
        }

        return item;
    }

    public List<Item> AddItems(IEnumerable<Enums.ItemType> itemTypes)
    {
        List<Item> added = new();
        if (itemTypes == null)
            return added;

        foreach (Enums.ItemType itemType in itemTypes)
        {
            Item item = AddItem(itemType);
            if (item != null)
                added.Add(item);
        }

        return added;
    }

    public List<Item> AddItems(params Enums.ItemType[] itemTypes) => AddItems((IEnumerable<Enums.ItemType>)itemTypes);

    public bool RemoveItem(Item item) => item != null && item.Owner?.GameObject == GameObject && item.Destroy();

    public int RemoveItem(Enums.ItemType itemType, int count = 1)
    {
        if (Inventory == null || itemType == null || itemType == Enums.ItemType.None || count <= 0)
            return 0;

        int removed = 0;
        List<Item> currentItems = Items;
        for (int i = 0; i < currentItems.Count && removed < count; i++)
        {
            if (currentItems[i].Type == itemType && currentItems[i].Destroy())
                removed++;
        }

        return removed;
    }

    public bool HasItem(Enums.ItemType itemType) => CountItem(itemType) > 0;

    public int CountItem(Enums.ItemType itemType)
    {
        if (Inventory == null || itemType == null || itemType == Enums.ItemType.None)
            return 0;

        int count = 0;
#if SERVER_LE_10
        for (int i = 0; i < Inventory.items.Count; i++)
        {
            if (Inventory.items[i].id == itemType.Value)
                count++;
        }
#elif SERVER_GE_11
        foreach (ItemBase itemBase in Inventory.UserInventory.Items.Values)
        {
            if (itemBase != null && itemBase.ItemTypeId == itemType.Value)
                count++;
        }
#endif
        return count;
    }

    public void ClearInventory(bool clearAmmo = true)
    {
        if (Inventory == null)
            return;

#if SERVER_LE_10
        Inventory.items.Clear();
        CurrentItemType = Enums.ItemType.None;
#elif SERVER_GE_11
        ushort[] serials = Inventory.UserInventory.Items.Keys.ToArray();
        for (int i = 0; i < serials.Length; i++)
            Inventory.ServerRemoveItem(serials[i], null);
#endif
        if (clearAmmo)
            ClearAmmo();
    }

    public void ResetInventory(IEnumerable<Enums.ItemType> newItems, bool clearAmmo = true)
    {
        ClearInventory(clearAmmo);
        if (newItems != null)
            AddItems(newItems);
    }

    public bool DropHeldItem() => CurrentItem != null && CurrentItem.Drop();

    public Pickup SpawnPickup(Enums.ItemType itemType, float? durability = null) => Pickup.CreateAndSpawn(itemType, this, durability);

    public Pickup SpawnPickup(Enums.ItemType itemType, int ammo, uint attachmentsCode) =>
        Pickup.CreateAndSpawn(itemType, this, ammo, attachmentsCode);

    public Pickup SpawnPickup(Enums.ItemType itemType, int ammo, int sight, int barrel, int other) =>
        Pickup.CreateAndSpawn(itemType, this, ammo, sight, barrel, other);

    public Pickup SpawnPickup(Enums.ItemType itemType, Vector3 scale, float? durability = null) =>
        Pickup.CreateAndSpawn(itemType, this, durability, scale);

    public Pickup SpawnPickup(Enums.ItemType itemType, float scaleX, float scaleY, float scaleZ, float? durability = null) =>
        Pickup.CreateAndSpawn(itemType, this, durability, new Vector3(scaleX, scaleY, scaleZ));

    public void DropAllItems()
    {
        if (Inventory == null)
            return;

#if SERVER_LE_10
        Inventory.ServerDropAll();
#elif SERVER_GE_11
        Inventory.ServerDropEverything();
#endif
    }

#if SERVER_LE_10
    private int GetLegacyAmmoBoxIndex(Enums.ItemType ammoType)
    {
        if (ammoType == null)
            return -1;

        int id = ammoType.ToInt();
        if (AmmoBox?.types != null)
        {
            for (int i = 0; i < AmmoBox.types.Length; i++)
            {
                if ((int)AmmoBox.types[i].inventoryID == id)
                    return i;
            }
        }

        return id switch
        {
            22 => 0,
            28 => 1,
            29 => 2,
            _ => -1,
        };
    }
#endif

    public int GetAmmo(Enums.ItemType ammoType)
    {
        if (ammoType == null || !ammoType.IsAmmo)
            return 0;

#if SERVER_LE_9
        int idx = GetLegacyAmmoBoxIndex(ammoType);
        return idx >= 0 && AmmoBox != null ? AmmoBox.GetAmmo(idx) : 0;
#elif SERVER_IS_10
        int idx = GetLegacyAmmoBoxIndex(ammoType);
        return idx >= 0 && AmmoBox != null ? (int)AmmoBox[idx] : 0;
#elif SERVER_GE_11
        return Inventory != null ? Inventory.GetCurAmmo(ammoType.Value) : 0;
#endif
    }

    public void SetAmmo(Enums.ItemType ammoType, int amount)
    {
        if (ammoType == null || !ammoType.IsAmmo)
            return;

        amount = Mathf.Max(0, amount);
#if SERVER_LE_9
        int idx = GetLegacyAmmoBoxIndex(ammoType);
        if (idx < 0 || AmmoBox == null)
            return;

        int a0 = idx == 0 ? amount : AmmoBox.GetAmmo(0);
        int a1 = idx == 1 ? amount : AmmoBox.GetAmmo(1);
        int a2 = idx == 2 ? amount : AmmoBox.GetAmmo(2);
        AmmoBox.Networkamount = a0 + ":" + a1 + ":" + a2;
#elif SERVER_IS_10
        int idx = GetLegacyAmmoBoxIndex(ammoType);
        if (idx < 0 || AmmoBox == null)
            return;

        AmmoBox[idx] = (uint)amount;
#elif SERVER_GE_11
        Inventory?.ServerSetAmmo(ammoType.Value, amount);
#endif
    }

    public void AddAmmo(Enums.ItemType ammoType, int amount) => SetAmmo(ammoType, GetAmmo(ammoType) + amount);

    public void ClearAmmo()
    {
#if SERVER_LE_9
        if (AmmoBox != null)
            AmmoBox.Networkamount = "0:0:0";
#elif SERVER_IS_10
        AmmoBox?.Clear();
#elif SERVER_GE_11
        if (Inventory == null)
            return;

        Inventory.UserInventory.ReserveAmmo.Clear();
        Inventory.SendAmmoNextFrame = true;
#endif
    }

    #endregion

    #region Broadcasts & Hints

    public void Broadcast(string message, ushort duration = 5, bool monospaced = false)
    {
        if (string.IsNullOrEmpty(message) || duration < 1 || GameObject == null)
            return;

#if SERVER_LE_7
        SendConsoleMessage($"[BROADCAST:{duration}] {message}", "yellow");
#elif SERVER_IS_8
        if (Connection == null)
            return;

        BroadcastComponent?.CallTargetAddElement(Connection, message, duration, monospaced);
#elif SERVER_IS_9
        if (Connection == null)
            return;

        BroadcastComponent?.TargetAddElement(Connection, message, duration, monospaced);
#elif SERVER_GE_10
        if (Connection == null)
            return;

        var flags = (global::Broadcast.BroadcastFlags)(monospaced ? 1 : 0);
        BroadcastComponent?.TargetAddElement(Connection, message, duration, flags);
#endif
    }

    public void ClearBroadcasts()
    {
        if (GameObject == null)
            return;

#if SERVER_LE_7
        SendConsoleMessage("[CLEAR]", "grey");
#elif SERVER_IS_8
        if (Connection == null)
            return;

        BroadcastComponent?.CallTargetClearElements(Connection);
#elif SERVER_GE_9
        if (Connection == null)
            return;

        BroadcastComponent?.TargetClearElements(Connection);
#endif
    }

    /// <summary>
    /// Gets the player's HUD, which combines positioned hint elements from every plugin into one hint.
    /// </summary>
    public PlayerHud Hud => PlayerHud.Get(this);

#if SERVER_GE_10
    private AspectRatioSync _aspectRatioSync;
#endif

    /// <summary>
    /// Gets the aspect ratio (width / height) of the player's screen, as reported by their client, or 16:9 if it is
    /// unknown (not reported yet, or not available on game versions older than 10).
    /// </summary>
    public float AspectRatio
    {
        get
        {
            const float Default = 16f / 9f;
#if SERVER_GE_10
            if (_aspectRatioSync == null && GameObject != null)
                _aspectRatioSync = GameObject.GetComponent<AspectRatioSync>();

            if (_aspectRatioSync == null)
                return Default;

#if SERVER_GE_13
            float aspectRatio = _aspectRatioSync.AspectRatio;
#else
            // Older versions only sync the horizontal half field of view: XScreenEdge = atan(tan(YScreenEdge) * aspect).
            float aspectRatio = Mathf.Tan(_aspectRatioSync.XScreenEdge * Mathf.Deg2Rad) / Mathf.Tan(AspectRatioSync.YScreenEdge * Mathf.Deg2Rad);
#endif

            // The defaults (before the client reports anything) correspond to an aspect ratio of 1.
            return float.IsNaN(aspectRatio) || aspectRatio <= 1.01f || aspectRatio > 10f ? Default : aspectRatio;
#else
            return Default;
#endif
        }
    }

    /// <summary>
    /// Gets a value indicating whether the player is logged in to the Remote Admin panel.
    /// </summary>
    public bool HasRemoteAdminAccess => ServerRoles != null && ServerRoles.RemoteAdmin;

    /// <summary>
    /// Gets the name of the player's group in the game's Remote Admin config (config_remoteadmin), or
    /// <see langword="null"/>. Always <see langword="null"/> on v5, which has no Remote Admin groups.
    /// </summary>
    public string RemoteAdminGroup
    {
        get
        {
#if SERVER_IS_5
            return null;
#else
            PermissionsHandler handler = ServerStatic.PermissionsHandler;
            if (handler == null)
                return null;

#if SERVER_GE_10
            // The assigned group may differ from config members (e.g. set through SETGROUP).
            UserGroup group = ServerRoles?.Group;
            if (group != null)
            {
                foreach (KeyValuePair<string, UserGroup> entry in handler._groups)
                {
                    if (ReferenceEquals(entry.Value, group))
                        return entry.Key;
                }
            }
#endif
            return !string.IsNullOrEmpty(UserId) && handler._members.TryGetValue(UserId, out string name) ? name : null;
#endif
        }
    }

    /// <summary>
    /// Gets the name of the player's LegacyLab permission group (see <see cref="Permissions"/>).
    /// </summary>
    public string PermissionGroup => Permissions.GetGroupName(this);

    /// <summary>
    /// Determines whether the player has a LegacyLab permission (see <see cref="Permissions"/>).
    /// </summary>
    /// <param name="permission">The permission node, e.g. <c>myplugin.kick</c>.</param>
    /// <returns><see langword="true"/> if the player's group grants the permission.</returns>
    public bool HasPermission(string permission) => Permissions.Has(this, permission);

    /// <summary>
    /// Shows a plain hint (v10+), or a broadcast on v8-v9 and a console message on older versions. While the
    /// player's <see cref="Hud"/> has elements, the message is merged into it instead of replacing it (v8+).
    /// </summary>
    /// <param name="message">The hint text.</param>
    /// <param name="duration">The duration in seconds.</param>
    public void ShowHint(string message, float duration = 3f)
    {
        if (string.IsNullOrEmpty(message) || duration <= 0f || GameObject == null)
            return;

#if SERVER_IS_10
        if (IsHost)
            return;

        GameObject.GetComponent<HintDisplay>()?.Show(new TextHint(message, new HintParameter[] { new StringHintParameter(string.Empty) }, new HintEffect[] { new AlphaEffect(1f) }, duration));
#elif SERVER_GE_11
        if (ReferenceHub == null || ReferenceHub.isLocalPlayer)
            return;

        ReferenceHub.hints?.Show(new TextHint(message, new HintParameter[] { new StringHintParameter(string.Empty) }, new HintEffect[] { new AlphaEffect(1f) }, duration));
#elif SERVER_LE_7
        ushort seconds = (ushort)Mathf.Clamp(Mathf.CeilToInt(duration), 1, 300);
        SendConsoleMessage($"[HINT:{seconds}] {message}", "cyan");
#else
        ushort seconds = (ushort)Mathf.Clamp(Mathf.CeilToInt(duration), 1, 300);
        Broadcast(message, seconds, false);
#endif
    }

    #endregion

    #region Networking & Desync

    public bool IsHiddenFromAll => _isHiddenFromAll;

    public bool IsHiddenFromAny => _isHiddenFromAll || _hiddenFromPlayerIds.Count > 0;

    public bool IsHiddenFrom(Player observer)
    {
        if (observer == null || observer == this)
            return false;

        return _isHiddenFromAll || _hiddenFromPlayerIds.Contains(observer.Id);
    }

    public void HideFrom(Player observer)
    {
        if (observer == null || observer == this || observer.Id <= 0)
            return;

        if (_hiddenFromPlayerIds.Add(observer.Id))
            _activeVisibilityOverridesCount++;

#if SERVER_LE_6
        SendFakePosition(Vector3.up * 6000f, observer);
#endif
    }

    public void HideFrom(IEnumerable<Player> observers)
    {
        if (observers == null)
            return;

        foreach (Player observer in observers)
            HideFrom(observer);
    }

    public void ShowTo(Player observer)
    {
        if (observer == null || observer == this || observer.Id <= 0)
            return;

        if (_isHiddenFromAll)
        {
            _isHiddenFromAll = false;
            if (_activeVisibilityOverridesCount > 0)
                _activeVisibilityOverridesCount--;

            foreach (Player p in List)
            {
                if (p != null && p != this && p != observer && p.Id > 0 && _hiddenFromPlayerIds.Add(p.Id))
                    _activeVisibilityOverridesCount++;
            }
        }
        else if (_hiddenFromPlayerIds.Remove(observer.Id) && _activeVisibilityOverridesCount > 0)
        {
            _activeVisibilityOverridesCount--;
        }

#if SERVER_LE_6
        SendFakePosition(Position, observer);
#endif
    }

    public void ShowTo(IEnumerable<Player> observers)
    {
        if (observers == null)
            return;

        foreach (Player observer in observers)
            ShowTo(observer);
    }

    public void HideFromAll()
    {
        if (!_isHiddenFromAll)
        {
            _isHiddenFromAll = true;
            _activeVisibilityOverridesCount++;
        }

#if SERVER_LE_6
        foreach (Player p in List)
        {
            if (p != null && p != this)
                SendFakePosition(Vector3.up * 6000f, p);
        }
#endif
    }

    public void ShowToAll()
    {
        if (_isHiddenFromAll)
        {
            _isHiddenFromAll = false;
            if (_activeVisibilityOverridesCount > 0)
                _activeVisibilityOverridesCount--;
        }

        if (_hiddenFromPlayerIds.Count > 0)
        {
            _activeVisibilityOverridesCount = Math.Max(0, _activeVisibilityOverridesCount - _hiddenFromPlayerIds.Count);
            _hiddenFromPlayerIds.Clear();
        }

#if SERVER_LE_6
        foreach (Player p in List)
        {
            if (p != null && p != this)
                SendFakePosition(Position, p);
        }
#endif
    }

    private void RefreshActiveFakeStates(NetworkBehaviour dirtyBehaviour)
    {
        if (NetworkIdentity == null)
            return;

        if (_fakeNicknames.Count == 0 && _fakeCustomInfos.Count == 0 && _fakeBadges.Count == 0 && _fakeRoles.Count == 0 && _fakeScales.Count == 0)
            return;

        foreach (Player p in List)
        {
            if (p != null && p.Connection != null && !p.IsHost &&
                (_fakeNicknames.ContainsKey(p.Id) || _fakeCustomInfos.ContainsKey(p.Id) || _fakeBadges.ContainsKey(p.Id) || _fakeRoles.ContainsKey(p.Id) || _fakeScales.ContainsKey(p.Id)))
            {
                SendFakeStateToReceiver(p, dirtyBehaviour);
            }
        }
    }

    private void SendFakeStateToReceiver(
        Player receiver,
        NetworkBehaviour dirtyBehaviour,
        uint dirtyMask = uint.MaxValue)
    {
        if (GameObject == null || NetworkIdentity == null || receiver?.Connection == null || receiver.IsHost)
            return;

        _ = dirtyMask;
        Vector3 realScale = GameObject.transform.localScale;
#if SERVER_LE_8
        uint ccmDirty = NetworkHelper.GetSyncVarDirtyBits(CharacterClassManager);
        uint nickDirty = NetworkHelper.GetSyncVarDirtyBits(NicknameSync);
        uint rolesDirty = NetworkHelper.GetSyncVarDirtyBits(ServerRoles);
        int realClass = CharacterClassManager != null ? CharacterClassManager.curClass : 0;
        string realNick = NicknameSync != null ? NicknameSync.myNick : string.Empty;
        string realBadgeText = ServerRoles != null ? ServerRoles.MyText : string.Empty;
        string realBadgeColor = ServerRoles != null ? ServerRoles.MyColor : string.Empty;
#elif SERVER_IS_9
        global::RoleType realClass = CharacterClassManager != null ? CharacterClassManager.CurClass : global::RoleType.None;
        string realNick = NicknameSync != null ? NicknameSync._myNickSync : string.Empty;
        string realBadgeText = ServerRoles != null ? ServerRoles.MyText : string.Empty;
        string realBadgeColor = ServerRoles != null ? ServerRoles.MyColor : string.Empty;
#elif SERVER_IS_10
        global::RoleType realClass = CharacterClassManager != null ? CharacterClassManager.CurClass : global::RoleType.None;
        string realDisplay = NicknameSync != null ? NicknameSync._displayName : null;
        string realInfo = NicknameSync != null ? NicknameSync._customPlayerInfoString : string.Empty;
        string realBadgeText = ServerRoles != null ? ServerRoles.MyText : string.Empty;
        string realBadgeColor = ServerRoles != null ? ServerRoles.MyColor : string.Empty;
#elif SERVER_IS_11
        global::RoleType realClass = CharacterClassManager != null ? CharacterClassManager.CurClass : global::RoleType.None;
        string realDisplay = NicknameSync != null ? NicknameSync._displayName : null;
        string realInfo = NicknameSync != null ? NicknameSync._customPlayerInfoString : string.Empty;
        string realBadgeText = ServerRoles != null ? ServerRoles._myText : string.Empty;
        string realBadgeColor = ServerRoles != null ? ServerRoles._myColor : string.Empty;
#elif SERVER_GE_12
        string realDisplay = NicknameSync != null ? NicknameSync._displayName : null;
        string realInfo = NicknameSync != null ? NicknameSync._customPlayerInfoString : string.Empty;
        string realBadgeText = ServerRoles != null ? ServerRoles._myText : string.Empty;
        string realBadgeColor = ServerRoles != null ? ServerRoles._myColor : string.Empty;
#endif

        try
        {
            if (_fakeScales.TryGetValue(receiver.Id, out Vector3 fakeScale))
                GameObject.transform.localScale = fakeScale;

#if SERVER_LE_8
            if (receiver != this && CharacterClassManager != null && _fakeRoles.TryGetValue(receiver.Id, out Enums.RoleType fakeRole) && fakeRole != null)
                CharacterClassManager.curClass = fakeRole.Value;
            if (NicknameSync != null && _fakeNicknames.TryGetValue(receiver.Id, out string fakeNick))
                NicknameSync.myNick = fakeNick;
            if (ServerRoles != null && _fakeBadges.TryGetValue(receiver.Id, out KeyValuePair<string, string> fakeBadge))
            {
                ServerRoles.MyText = fakeBadge.Key;
                ServerRoles.MyColor = fakeBadge.Value;
            }
#elif SERVER_IS_9
            if (receiver != this && CharacterClassManager != null && _fakeRoles.TryGetValue(receiver.Id, out Enums.RoleType fakeRole) && fakeRole != null)
                CharacterClassManager.CurClass = fakeRole.Value;
            if (NicknameSync != null && _fakeNicknames.TryGetValue(receiver.Id, out string fakeNick))
                NicknameSync._myNickSync = fakeNick;
            if (ServerRoles != null && _fakeBadges.TryGetValue(receiver.Id, out KeyValuePair<string, string> fakeBadge))
            {
                ServerRoles.MyText = fakeBadge.Key;
                ServerRoles.MyColor = fakeBadge.Value;
            }
#elif SERVER_IS_10
            if (receiver != this && CharacterClassManager != null && _fakeRoles.TryGetValue(receiver.Id, out Enums.RoleType fakeRole) && fakeRole != null)
                CharacterClassManager.CurClass = fakeRole.Value;
            if (NicknameSync != null)
            {
                if (_fakeNicknames.TryGetValue(receiver.Id, out string fakeNick))
                    NicknameSync._displayName = fakeNick;
                if (_fakeCustomInfos.TryGetValue(receiver.Id, out string fakeInfo))
                    NicknameSync._customPlayerInfoString = fakeInfo;
            }

            if (ServerRoles != null && _fakeBadges.TryGetValue(receiver.Id, out KeyValuePair<string, string> fakeBadge))
            {
                ServerRoles.MyText = fakeBadge.Key;
                ServerRoles.MyColor = fakeBadge.Value;
            }
#elif SERVER_IS_11
            if (receiver != this && CharacterClassManager != null && _fakeRoles.TryGetValue(receiver.Id, out Enums.RoleType fakeRole) && fakeRole != null)
                CharacterClassManager.CurClass = fakeRole.Value;
            if (NicknameSync != null)
            {
                if (_fakeNicknames.TryGetValue(receiver.Id, out string fakeNick))
                    NicknameSync._displayName = fakeNick;
                if (_fakeCustomInfos.TryGetValue(receiver.Id, out string fakeInfo))
                    NicknameSync._customPlayerInfoString = fakeInfo;
            }

            if (ServerRoles != null && _fakeBadges.TryGetValue(receiver.Id, out KeyValuePair<string, string> fakeBadge))
            {
                ServerRoles._myText = fakeBadge.Key;
                ServerRoles._myColor = fakeBadge.Value;
            }
#elif SERVER_GE_12
            if (NicknameSync != null)
            {
                if (_fakeNicknames.TryGetValue(receiver.Id, out string fakeNick))
                    NicknameSync._displayName = fakeNick;
                if (_fakeCustomInfos.TryGetValue(receiver.Id, out string fakeInfo))
                    NicknameSync._customPlayerInfoString = fakeInfo;
            }

            if (ServerRoles != null && _fakeBadges.TryGetValue(receiver.Id, out KeyValuePair<string, string> fakeBadge))
            {
                ServerRoles._myText = fakeBadge.Key;
                ServerRoles._myColor = fakeBadge.Value;
            }
#endif

            NetworkHelper.SendSpawnMessage(NetworkIdentity, receiver);
#if SERVER_LE_8
            if (CharacterClassManager != null && (dirtyBehaviour == null || dirtyBehaviour == CharacterClassManager || _fakeRoles.ContainsKey(receiver.Id)))
            {
                NetworkHelper.SendUpdateVarsMessage(NetworkIdentity, CharacterClassManager, receiver, 2U);
            }

            if (NicknameSync != null && (dirtyBehaviour == null || dirtyBehaviour == NicknameSync || _fakeNicknames.ContainsKey(receiver.Id)))
            {
                NetworkHelper.SendUpdateVarsMessage(NetworkIdentity, NicknameSync, receiver, 1U);
            }

            if (ServerRoles != null && (dirtyBehaviour == null || dirtyBehaviour == ServerRoles || _fakeBadges.ContainsKey(receiver.Id)))
            {
                NetworkHelper.SendUpdateVarsMessage(NetworkIdentity, ServerRoles, receiver, 3U);
            }
#else
            _ = dirtyBehaviour;
            _ = dirtyMask;
#endif

#if SERVER_GE_12
            if (receiver != this && ReferenceHub != null && receiver.ReferenceHub != null &&
                _fakeRoles.TryGetValue(receiver.Id, out Enums.RoleType fakeRoleSync) && fakeRoleSync != null)
            {
                receiver.Connection.Send(new RoleSyncInfo(ReferenceHub, fakeRoleSync.Value, receiver.ReferenceHub));
            }
#endif
        }
        finally
        {
            GameObject.transform.localScale = realScale;
#if SERVER_LE_8
            if (CharacterClassManager != null)
            {
                CharacterClassManager.curClass = realClass;
                NetworkHelper.SetSyncVarDirtyBits(CharacterClassManager, ccmDirty);
            }

            if (NicknameSync != null)
            {
                NicknameSync.myNick = realNick;
                NetworkHelper.SetSyncVarDirtyBits(NicknameSync, nickDirty);
            }

            if (ServerRoles != null)
            {
                ServerRoles.MyText = realBadgeText;
                ServerRoles.MyColor = realBadgeColor;
                NetworkHelper.SetSyncVarDirtyBits(ServerRoles, rolesDirty);
            }
#elif SERVER_IS_9
            if (CharacterClassManager != null)
                CharacterClassManager.CurClass = realClass;
            if (NicknameSync != null)
                NicknameSync._myNickSync = realNick;
            if (ServerRoles != null)
            {
                ServerRoles.MyText = realBadgeText;
                ServerRoles.MyColor = realBadgeColor;
            }
#elif SERVER_IS_10
            if (CharacterClassManager != null)
                CharacterClassManager.CurClass = realClass;
            if (NicknameSync != null)
            {
                NicknameSync._displayName = realDisplay;
                NicknameSync._customPlayerInfoString = realInfo;
            }

            if (ServerRoles != null)
            {
                ServerRoles.MyText = realBadgeText;
                ServerRoles.MyColor = realBadgeColor;
            }
#elif SERVER_IS_11
            if (CharacterClassManager != null)
                CharacterClassManager.CurClass = realClass;
            if (NicknameSync != null)
            {
                NicknameSync._displayName = realDisplay;
                NicknameSync._customPlayerInfoString = realInfo;
            }

            if (ServerRoles != null)
            {
                ServerRoles._myText = realBadgeText;
                ServerRoles._myColor = realBadgeColor;
            }
#elif SERVER_GE_12
            if (NicknameSync != null)
            {
                NicknameSync._displayName = realDisplay;
                NicknameSync._customPlayerInfoString = realInfo;
            }

            if (ServerRoles != null)
            {
                ServerRoles._myText = realBadgeText;
                ServerRoles._myColor = realBadgeColor;
            }
#endif
        }
    }

    public void ChangeAppearance(Enums.RoleType fakeRole, Player receiver)
    {
        if (fakeRole == null || receiver == null || receiver == this || receiver.Connection == null)
            return;

        if (fakeRole.Value == Enums.RoleType.None.Value)
            _fakeRoles.Remove(receiver.Id);
        else
            _fakeRoles[receiver.Id] = fakeRole;

#if SERVER_GE_12
        if (ReferenceHub != null && receiver.ReferenceHub != null)
        {
            receiver.Connection.Send(new RoleSyncInfo(ReferenceHub, fakeRole.Value == Enums.RoleType.None.Value ? RoleType.Value : fakeRole.Value, receiver.ReferenceHub));
        }
#else
        if (NetworkIdentity != null && CharacterClassManager != null)
        {
            SendFakeStateToReceiver(receiver, CharacterClassManager);
        }
#endif
    }

    public void ChangeAppearance(Enums.RoleType fakeRole, IEnumerable<Player> receivers = null)
    {
        if (fakeRole == null)
            return;

        IEnumerable<Player> targets = receivers ?? List;
        foreach (Player receiver in targets)
        {
            if (receiver != null && receiver != this)
                ChangeAppearance(fakeRole, receiver);
        }
    }

    public void SendFakeNickname(string fakeNickname, Player receiver)
    {
        if (NetworkIdentity == null || NicknameSync == null || receiver?.Connection == null)
            return;

        if (string.IsNullOrEmpty(fakeNickname))
            _fakeNicknames.Remove(receiver.Id);
        else
            _fakeNicknames[receiver.Id] = fakeNickname;

        SendFakeStateToReceiver(receiver, NicknameSync);
    }

    public void SendFakeNickname(string fakeNickname, IEnumerable<Player> receivers = null)
    {
        IEnumerable<Player> targets = receivers ?? List;
        foreach (Player receiver in targets)
        {
            if (receiver != null)
                SendFakeNickname(fakeNickname, receiver);
        }
    }

    public void SendFakeCustomInfo(string fakeCustomInfo, Player receiver)
    {
        if (NetworkIdentity == null || NicknameSync == null || receiver?.Connection == null)
            return;

#if SERVER_GE_10
        if (string.IsNullOrEmpty(fakeCustomInfo))
            _fakeCustomInfos.Remove(receiver.Id);
        else
            _fakeCustomInfos[receiver.Id] = fakeCustomInfo;

        SendFakeStateToReceiver(receiver, NicknameSync);
#else
        SendFakeNickname(fakeCustomInfo, receiver);
#endif
    }

    public void SendFakeBadge(string fakeText, string fakeColor, Player receiver)
    {
        if (NetworkIdentity == null || ServerRoles == null || receiver?.Connection == null)
            return;

        if (string.IsNullOrEmpty(fakeText) && (string.IsNullOrEmpty(fakeColor) || fakeColor == "default"))
        {
            _fakeBadges.Remove(receiver.Id);
        }
        else
        {
            string text = fakeText ?? string.Empty;
            string color = string.IsNullOrEmpty(fakeColor)
                ? (string.IsNullOrEmpty(text) ? "default" : "silver")
                : (fakeColor == "default" && !string.IsNullOrEmpty(text) ? "silver" : fakeColor);
            _fakeBadges[receiver.Id] = new KeyValuePair<string, string>(text, color);
        }

        SendFakeStateToReceiver(receiver, ServerRoles);
    }

    public void SendFakeBadge(string fakeText, string fakeColor = "default", IEnumerable<Player> receivers = null)
    {
        IEnumerable<Player> targets = receivers ?? List;
        foreach (Player receiver in targets)
        {
            if (receiver != null)
                SendFakeBadge(fakeText, fakeColor, receiver);
        }
    }

    public void SendFakeScale(Vector3 fakeScale, Player receiver)
    {
        if (GameObject == null || NetworkIdentity == null || receiver?.Connection == null)
            return;

        if (fakeScale == Vector3.one || fakeScale == Scale)
            _fakeScales.Remove(receiver.Id);
        else
            _fakeScales[receiver.Id] = fakeScale;

        SendFakeStateToReceiver(receiver, null);
    }

    public void SendFakeScale(float x, float y, float z, Player receiver) =>
        SendFakeScale(new Vector3(x, y, z), receiver);

    public void SendFakeScale(float uniformScale, Player receiver) =>
        SendFakeScale(new Vector3(uniformScale, uniformScale, uniformScale), receiver);

    public void SendFakeScale(Vector3 fakeScale, IEnumerable<Player> receivers = null)
    {
        IEnumerable<Player> targets = receivers ?? List;
        foreach (Player receiver in targets)
        {
            if (receiver != null)
                SendFakeScale(fakeScale, receiver);
        }
    }

    public void SendFakeScale(float x, float y, float z, IEnumerable<Player> receivers = null) =>
        SendFakeScale(new Vector3(x, y, z), receivers);

    public void SendFakePosition(Vector3 fakePosition, Player receiver)
    {
        if (receiver?.Connection == null || receiver == this)
            return;

#if SERVER_LE_6
        if (NetworkIdentity != null && MovementSync != null)
        {
            Vector3 realPos = MovementSync.position;
            NetworkHelper.SendFakeSyncVars(
                NetworkIdentity,
                MovementSync,
                () => MovementSync.position = fakePosition,
                () => MovementSync.position = realPos,
                receiver,
                2U);
        }
#elif SERVER_GE_7 && SERVER_LE_8
        if (PlayerPositionManager.singleton != null)
        {
            PlayerPositionData data = new()
            {
                position = fakePosition,
                rotation = Rotation.eulerAngles.y,
                playerID = Id,
            };
            PlayerPositionManager.singleton.CallTargetTransmit(receiver.Connection, new[] { data });
        }
#elif SERVER_GE_9 && SERVER_LE_10
        if (NetworkIdentity != null && MovementSync != null)
        {
            Vector3 realPos = Position;
            try
            {
                GameObject.transform.position = fakePosition;
                NetworkHelper.SendSpawnMessage(NetworkIdentity, receiver);
            }
            finally
            {
                GameObject.transform.position = realPos;
            }
        }
#elif SERVER_IS_11
        PlayerPositionData data = new(fakePosition, Rotation.eulerAngles.y, Id);
        receiver.Connection.Send(new PositionPPMMessage(new[] { data }, 1, 0), 1);
#elif SERVER_GE_12
        if (ReferenceHub != null && receiver.ReferenceHub != null)
        {
            FpcExtensionMethods.TryOverridePosition(ReferenceHub, fakePosition, Vector3.zero);
        }
#endif
    }

    public void SendFakePosition(float x, float y, float z, Player receiver) =>
        SendFakePosition(new Vector3(x, y, z), receiver);

    public void Resync(Player receiver)
    {
        if (receiver?.Connection == null)
            return;

        _fakeRoles.Remove(receiver.Id);
        _fakeNicknames.Remove(receiver.Id);
        _fakeCustomInfos.Remove(receiver.Id);
        _fakeBadges.Remove(receiver.Id);
        _fakeScales.Remove(receiver.Id);

        if (receiver != this)
        {
            ShowTo(receiver);
            SendFakeScale(Scale, receiver);
            ChangeAppearance(RoleType, receiver);
            SendFakePosition(Position, receiver);
        }

        SendFakeNickname(DisplayNickname, receiver);
#if SERVER_GE_10
        SendFakeCustomInfo(CustomInfo, receiver);
#endif
        SendFakeBadge(BadgeText, BadgeColor, receiver);

        _fakeRoles.Remove(receiver.Id);
        _fakeNicknames.Remove(receiver.Id);
        _fakeCustomInfos.Remove(receiver.Id);
        _fakeBadges.Remove(receiver.Id);
        _fakeScales.Remove(receiver.Id);
    }

    public void Resync(IEnumerable<Player> receivers = null)
    {
        if (receivers == null)
            ShowToAll();

        IEnumerable<Player> targets = receivers ?? List;
        foreach (Player receiver in targets)
        {
            if (receiver != null)
                Resync(receiver);
        }
    }

    public void ResyncToAll() => Resync((IEnumerable<Player>)null);

    #endregion

    #endregion

    internal static Player Get(GameObject go)
    {
        if (go == null)
            return null;

        if (Dictionary.TryGetValue(go, out Player player))
            return player;

        player = new Player(go);
        Dictionary[go] = player;
        if (player.Id > 0)
            IdsCache[player.Id] = player;
        if (!string.IsNullOrEmpty(player.UserId))
            UserIdsCache[player.UserId] = player;

        return player;
    }

#if SERVER_GE_9
    internal static Player Get(ReferenceHub hub) => hub != null ? Get(hub.gameObject) : null;
#endif

    public static Player Get(int id)
    {
        if (id <= 0)
            return null;

        if (IdsCache.TryGetValue(id, out Player player) && player != null)
            return player;

        foreach (var p in Dictionary.Values)
        {
            if (p.Id == id)
            {
                IdsCache[id] = p;
                return p;
            }
        }

        return null;
    }

    public static Player Get(string userId)
    {
        if (string.IsNullOrEmpty(userId))
            return null;

        if (UserIdsCache.TryGetValue(userId, out Player player) && player != null)
            return player;

        foreach (var p in Dictionary.Values)
        {
            if (string.Equals(p.UserId, userId, System.StringComparison.OrdinalIgnoreCase))
            {
                UserIdsCache[userId] = p;
                return p;
            }
        }

        return null;
    }

    internal static void Remove(GameObject go)
    {
        if (go == null || !Dictionary.TryGetValue(go, out Player player))
            return;

        if (player._isHiddenFromAll && _activeVisibilityOverridesCount > 0)
            _activeVisibilityOverridesCount--;
        if (player._hiddenFromPlayerIds.Count > 0)
            _activeVisibilityOverridesCount = Math.Max(0, _activeVisibilityOverridesCount - player._hiddenFromPlayerIds.Count);
        player._isHiddenFromAll = false;
        player._hiddenFromPlayerIds.Clear();
        player._fakeRoles.Clear();
        player._fakeNicknames.Clear();
        player._fakeCustomInfos.Clear();
        player._fakeBadges.Clear();
        player._fakeScales.Clear();
        PlayerHud.Destroy(player);

        Dictionary.Remove(go);
        if (!string.IsNullOrEmpty(player.UserId))
            UserIdsCache.Remove(player.UserId);
        if (player.Id > 0)
            IdsCache.Remove(player.Id);
    }

    public static void Initialize()
    {
        PlayerHud.Reset();
        Dictionary.Clear();
        UserIdsCache.Clear();
        IdsCache.Clear();
        _activeVisibilityOverridesCount = 0;
    }
}
