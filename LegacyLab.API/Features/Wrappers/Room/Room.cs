using System;
using System.Collections.Generic;
using System.Linq;

using LegacyLab.API.Enums;
using UnityEngine;

#if SERVER_GE_11
using BaseRoom = MapGeneration.RoomIdentifier;
#else
using BaseRoom = UnityEngine.GameObject;
#endif

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// Cross-version wrapper for facility rooms.
/// </summary>
public partial class Room : IEquatable<Room>
{
    private static readonly List<Room> CachedList = new();
    private static readonly Dictionary<RoomType, Room> CachedByType = new();
    private static readonly Dictionary<string, Room> CachedByName = new(StringComparer.OrdinalIgnoreCase);
#if SERVER_GE_11
    private static readonly Dictionary<MapGeneration.RoomIdentifier, Room> CachedByIdentifier = new();
#else
    private static readonly Dictionary<GameObject, Room> CachedByGameObject = new();
#endif
    private static readonly object LockObj = new();
    private static bool _isCachePopulated;
    private static bool _isPopulating;

    private readonly Vector3 _fallbackPosition;
    private readonly Quaternion _fallbackRotation;
    private List<Door> _cachedDoors;

#if SERVER_GE_11
    public BaseRoom Base { get; }

    internal Room(MapGeneration.RoomIdentifier identifier)
    {
        Base = identifier;
        GameObject = identifier != null ? identifier.gameObject : null;
        Transform = identifier != null ? identifier.transform : null;
        Type = identifier != null ? (RoomType)identifier.Name : RoomType.Unknown;
        Zone = identifier != null ? ConvertZone(identifier.Zone, identifier.Name) : ZoneType.Unknown;
        Name = identifier != null ? identifier.Name.ToString() : string.Empty;
        _fallbackPosition = Vector3.zero;
        _fallbackRotation = Quaternion.identity;
    }
#else
    public BaseRoom Base => GameObject;
#endif

    internal Room(RoomType type, ZoneType zone, string name, GameObject gameObject, Vector3 fallbackPosition, Quaternion fallbackRotation)
    {
#if SERVER_GE_11
        Base = null;
#endif
        Type = type;
        Zone = zone;
        Name = name;
        GameObject = gameObject;
        Transform = gameObject != null ? gameObject.transform : null;
        _fallbackPosition = fallbackPosition;
        _fallbackRotation = fallbackRotation;
    }

    public RoomType Type { get; }

    public ZoneType Zone { get; }

    public string Name { get; }

    public GameObject GameObject { get; }

    public Transform Transform { get; }

    public Vector3 Position => Transform != null ? Transform.position : _fallbackPosition;

    public Quaternion Rotation => Transform != null ? Transform.rotation : _fallbackRotation;

    public float PositionX => Position.x;

    public float PositionY => Position.y;

    public float PositionZ => Position.z;

    public IEnumerable<Player> Players => Player.List.Where(p => p.IsAlive && p.Room == this);

    public IEnumerable<Door> Doors
    {
        get
        {
            if (_cachedDoors != null)
                return _cachedDoors;

            List<Door> doors = new();
            foreach (Door d in Door.List)
            {
                if (d != null && GetByPosition(d.Position) == this)
                    doors.Add(d);
            }

            _cachedDoors = doors;
            return _cachedDoors;
        }
    }

    public IEnumerable<Pickup> Pickups => Pickup.List.Where(p => GetByPosition(p.Position) == this);

    public static List<Room> List
    {
        get
        {
            EnsureCachePopulated();
            return CachedList;
        }
    }

    public static void ClearCache()
    {
        lock (LockObj)
        {
            CachedList.Clear();
            CachedByType.Clear();
            CachedByName.Clear();
#if SERVER_GE_11
            CachedByIdentifier.Clear();
#else
            CachedByGameObject.Clear();
#endif
            _isCachePopulated = false;
        }
    }

    public static Room Get(RoomType type)
    {
        if (type == null || type == RoomType.Unknown)
            return null;

        EnsureCachePopulated();
        if (CachedByType.TryGetValue(type, out Room room))
            return room;

        return null;
    }

    public static Room Get(string name)
    {
        if (string.IsNullOrEmpty(name))
            return null;

        EnsureCachePopulated();
        if (CachedByName.TryGetValue(name, out Room room))
            return room;

        if (RoomType.TryParse(name, out RoomType type))
            return Get(type);

        return null;
    }

    public static Room Get(float x, float y, float z) => GetByPosition(new Vector3(x, y, z));

    public static Room GetByPosition(Vector3 position)
    {
        EnsureCachePopulated();

#if !SERVER_GE_14
        // v14 moved the surface (about y = 300) and the pocket dimension; RoomUtils covers both there.
        if (position.y > 900f)
            return Get(RoomType.Surface);

        if (position.y < -1500f)
            return Get(RoomType.Pocket);
#endif

#if SERVER_GE_14
        if (MapGeneration.RoomUtils.TryGetRoom(position, out MapGeneration.RoomIdentifier identifier))
            return Get(identifier);
#elif SERVER_GE_11
        MapGeneration.RoomIdentifier identifier = MapGeneration.RoomIdUtils.RoomAtPosition(position);
        if (identifier == null)
        {
#if SERVER_IS_11
            identifier = MapGeneration.RoomIdUtils.RoomAtPositionRaycasts(position);
#else
            identifier = MapGeneration.RoomIdUtils.RoomAtPositionRaycasts(position, true);
#endif
        }

        if (identifier != null)
            return Get(identifier);
#else
        if (SECTR_Sector.All != null && SECTR_Sector.All.Count > 0)
        {
            Room bestSectorRoom = null;
            float bestSectorDistSq = float.MaxValue;
            for (int i = 0; i < SECTR_Sector.All.Count; i++)
            {
                SECTR_Sector sector = SECTR_Sector.All[i];
                if (sector != null && sector.gameObject != null && sector.TotalBounds.Contains(position))
                {
                    if (!CachedByGameObject.TryGetValue(sector.gameObject, out Room sectorRoom) && sector.transform.parent != null)
                        CachedByGameObject.TryGetValue(sector.transform.parent.gameObject, out sectorRoom);

                    if (sectorRoom != null)
                    {
                        float distSq = (sectorRoom.Position - position).sqrMagnitude;
                        if (distSq < bestSectorDistSq)
                        {
                            bestSectorDistSq = distSq;
                            bestSectorRoom = sectorRoom;
                        }
                    }
                }
            }

            if (bestSectorRoom != null)
                return bestSectorRoom;
        }
#endif

        Room closest = null;
        float minDistanceSq = float.MaxValue;
        foreach (Room room in CachedList)
        {
            if (room.Transform == null && room.Type != RoomType.Surface && room.Type != RoomType.Pocket)
                continue;

            Vector3 roomPos = room.Position;
            if (Math.Abs(roomPos.y - position.y) > 15f)
                continue;

            float dx = roomPos.x - position.x;
            float dz = roomPos.z - position.z;
            float distSq = (dx * dx) + (dz * dz);

            if (distSq < minDistanceSq)
            {
                minDistanceSq = distSq;
                closest = room;
            }
        }

        return closest;
    }

    public static Room GetByPosition(float x, float y, float z) => GetByPosition(new Vector3(x, y, z));

    public static Room GetAt(Vector3 position) => GetByPosition(position);

    public static Room GetAt(float x, float y, float z) => GetByPosition(new Vector3(x, y, z));

    public void Teleport(Player player)
    {
        if (player != null)
            player.TeleportTo(this);
    }

#if SERVER_GE_11
    internal static Room Get(MapGeneration.RoomIdentifier identifier)
    {
        if (identifier == null)
            return null;

        EnsureCachePopulated();
        if (CachedByIdentifier.TryGetValue(identifier, out Room room))
            return room;

        room = new Room(identifier);
        lock (LockObj)
        {
            CachedList.Add(room);
            CachedByIdentifier[identifier] = room;
        }

        return room;
    }

    private static ZoneType ConvertZone(MapGeneration.FacilityZone zone, MapGeneration.RoomName name)
    {
        if (name == MapGeneration.RoomName.Pocket)
            return ZoneType.PocketDimension;

        return zone switch
        {
            MapGeneration.FacilityZone.LightContainment => ZoneType.LightContainment,
            MapGeneration.FacilityZone.HeavyContainment => ZoneType.HeavyContainment,
            MapGeneration.FacilityZone.Entrance => ZoneType.Entrance,
            MapGeneration.FacilityZone.Surface => ZoneType.Surface,
            _ => ZoneType.Unknown,
        };
    }
#endif

    public Vector3 TransformPoint(Vector3 localPoint)
    {
        if (Transform != null)
            return Transform.TransformPoint(localPoint);

        return Position + (Rotation * localPoint);
    }

    public Vector3 InverseTransformPoint(Vector3 worldPoint)
    {
        if (Transform != null)
            return Transform.InverseTransformPoint(worldPoint);

        return Quaternion.Inverse(Rotation) * (worldPoint - Position);
    }

    public bool Equals(Room other)
    {
        if (ReferenceEquals(null, other))
            return false;
        if (ReferenceEquals(this, other))
            return true;

        if (GameObject != null && other.GameObject != null)
            return GameObject == other.GameObject;

        return Type == other.Type && Position == other.Position;
    }

    public override bool Equals(object obj) => ReferenceEquals(this, obj) || (obj is Room other && Equals(other));

    public override int GetHashCode() => GameObject != null ? GameObject.GetHashCode() : Type.GetHashCode();

    public static bool operator ==(Room left, Room right) => Equals(left, right);

    public static bool operator !=(Room left, Room right) => !Equals(left, right);

    public override string ToString() => $"Room(Type={Type.Name}, Zone={Zone}, Pos={Position})";

    private static void EnsureCachePopulated()
    {
        if (_isCachePopulated || _isPopulating)
            return;

        lock (LockObj)
        {
            if (_isCachePopulated || _isPopulating)
                return;

            _isPopulating = true;
            try
            {
#if SERVER_GE_11
                if (MapGeneration.RoomIdentifier.AllRoomIdentifiers != null && MapGeneration.RoomIdentifier.AllRoomIdentifiers.Count > 0)
                {
                    foreach (MapGeneration.RoomIdentifier identifier in MapGeneration.RoomIdentifier.AllRoomIdentifiers)
                    {
                        if (identifier == null)
                            continue;

                        Room room = new(identifier);
                        CachedList.Add(room);
                        CachedByIdentifier[identifier] = room;

                        if (!CachedByType.ContainsKey(room.Type))
                            CachedByType[room.Type] = room;

                        if (!string.IsNullOrEmpty(room.Name) && !CachedByName.ContainsKey(room.Name))
                            CachedByName[room.Name] = room;
                    }

                    _isCachePopulated = true;
                }
#else
                // 1. Primary legacy source: Rid components (placed on all generated rooms across v5-v10)
                Rid[] allRids = UnityEngine.Object.FindObjectsOfType<Rid>();
                if (allRids != null && allRids.Length > 0)
                {
                    foreach (Rid rid in allRids)
                    {
                        if (rid == null)
                            continue;

                        string id = rid.id;
                        if (string.IsNullOrEmpty(id))
                        {
                            try
                            {
                                MeshRenderer mr = rid.GetComponentInChildren<MeshRenderer>();
                                if (mr != null && mr.sharedMaterial != null && mr.sharedMaterial.mainTexture != null)
                                    id = mr.sharedMaterial.mainTexture.name;
                            }
                            catch
                            {
                            }
                        }

                        SECTR_Sector parentSector = rid.GetComponentInParent<SECTR_Sector>();
                        GameObject go = parentSector != null
                            ? parentSector.gameObject
                            : (rid.transform.parent != null ? rid.transform.parent.gameObject : rid.gameObject);

                        if (string.IsNullOrEmpty(id))
                            id = go.name;

                        id = id.Replace("(Clone)", string.Empty).Trim();
                        ZoneType zone = ResolveZoneRaw(rid.transform.position, go.transform);
                        RoomType type = RoomType.ParseFromLabel(id, zone);
                        if (type == RoomType.Unknown)
                            type = RoomType.ParseFromLabel(go.name, zone);

                        if (type != RoomType.Unknown && type.Zone != ZoneType.Unknown)
                            zone = type.Zone;

                        Room room = new(type, zone, id, go, rid.transform.position, rid.transform.rotation);
                        CachedList.Add(room);

                        if (!CachedByType.ContainsKey(room.Type))
                            CachedByType[room.Type] = room;

                        if (!string.IsNullOrEmpty(room.Name) && !CachedByName.ContainsKey(room.Name))
                            CachedByName[room.Name] = room;

                        CachedByGameObject[go] = room;
                        if (rid.gameObject != null)
                            CachedByGameObject[rid.gameObject] = room;
                        if (parentSector != null && parentSector.gameObject != null)
                            CachedByGameObject[parentSector.gameObject] = room;
                    }
                }

                // 2. Secondary legacy source: SECTR_Sector.All (active room sectors across v5-v10)
                if (SECTR_Sector.All != null && SECTR_Sector.All.Count > 0)
                {
                    foreach (SECTR_Sector sector in SECTR_Sector.All)
                    {
                        if (sector == null || sector.gameObject == null)
                            continue;

                        GameObject go = sector.gameObject;
                        if (CachedByGameObject.ContainsKey(go))
                            continue;

                        string id = go.name.Replace("(Clone)", string.Empty).Trim();
                        Rid rid = sector.GetComponentInChildren<Rid>();
                        if (rid != null && !string.IsNullOrEmpty(rid.id))
                            id = rid.id.Replace("(Clone)", string.Empty).Trim();

                        ZoneType zone = ResolveZoneRaw(sector.transform.position, go.transform);
                        RoomType type = RoomType.ParseFromLabel(id, zone);
                        if (type == RoomType.Unknown)
                            type = RoomType.ParseFromLabel(go.name, zone);

                        if (type != RoomType.Unknown && type.Zone != ZoneType.Unknown)
                            zone = type.Zone;

                        Room room = new(type, zone, id, go, sector.transform.position, sector.transform.rotation);
                        CachedList.Add(room);

                        if (!CachedByType.ContainsKey(room.Type))
                            CachedByType[room.Type] = room;

                        if (!string.IsNullOrEmpty(room.Name) && !CachedByName.ContainsKey(room.Name))
                            CachedByName[room.Name] = room;

                        CachedByGameObject[go] = room;
                        if (rid != null && rid.gameObject != null)
                            CachedByGameObject[rid.gameObject] = room;
                    }
                }

                // 3. Fallback for RoomManager if present
                RoomManager roomManager = UnityEngine.Object.FindObjectOfType<RoomManager>();
                if (roomManager != null && roomManager.rooms != null && roomManager.rooms.Count > 0)
                {
                    foreach (RoomManager.Room nativeRoom in roomManager.rooms)
                    {
                        if (nativeRoom == null || nativeRoom.roomPrefab == null)
                            continue;

                        GameObject go = nativeRoom.roomPrefab;
                        if (CachedByGameObject.ContainsKey(go))
                            continue;

                        string id = (nativeRoom.label ?? go.name).Replace("(Clone)", string.Empty).Trim();
                        Transform tr = go.transform != null ? go.transform : nativeRoom.readonlyPoint;
                        Vector3 pos = tr != null ? tr.position : Vector3.zero;
                        Quaternion rot = tr != null ? tr.rotation : Quaternion.identity;

                        ZoneType zone = ResolveZoneRaw(pos, tr);
                        RoomType type = RoomType.ParseFromLabel(id, zone);
                        if (type != RoomType.Unknown && type.Zone != ZoneType.Unknown)
                            zone = type.Zone;

                        Room room = new(type, zone, id, go, pos, rot);
                        CachedList.Add(room);

                        if (!CachedByType.ContainsKey(room.Type))
                            CachedByType[room.Type] = room;

                        if (!string.IsNullOrEmpty(room.Name) && !CachedByName.ContainsKey(room.Name))
                            CachedByName[room.Name] = room;

                        CachedByGameObject[go] = room;
                    }
                }

                EnsureSpecialRoomsLegacy();
                _isCachePopulated = CachedList.Count > 0;
#endif
            }
            finally
            {
                _isPopulating = false;
            }
        }
    }

#if SERVER_LE_10
    private static ZoneType ResolveZoneRaw(Vector3 position, Transform roomTransform)
    {
        if (position.y > 800f)
            return ZoneType.Surface;

        if (position.y < -1500f)
            return ZoneType.PocketDimension;

        if (roomTransform != null)
        {
            Transform current = roomTransform;
            while (current != null)
            {
                string name = current.name;
                if (!string.IsNullOrEmpty(name))
                {
                    if (name.IndexOf("Entrance", StringComparison.OrdinalIgnoreCase) >= 0)
                        return ZoneType.Entrance;
                    if (name.IndexOf("Heavy", StringComparison.OrdinalIgnoreCase) >= 0)
                        return ZoneType.HeavyContainment;
                    if (name.IndexOf("Light", StringComparison.OrdinalIgnoreCase) >= 0)
                        return ZoneType.LightContainment;
                }

                current = current.parent;
            }
        }

        if (position.y > -200f && position.y < 200f)
            return ZoneType.LightContainment;

        if (position.y > -1200f && position.y < -800f)
            return ZoneType.HeavyContainment;

        return ZoneType.Unknown;
    }

    private static void EnsureSpecialRoomsLegacy()
    {
        if (!CachedByType.ContainsKey(RoomType.Surface))
        {
            GameObject surfaceObj = GameObject.Find("Surface") ??
                                    GameObject.Find("Outside") ??
                                    GameObject.FindWithTag("SP_MTF") ??
                                    GameObject.FindWithTag("SP_CI");

            Vector3 pos = surfaceObj != null ? surfaceObj.transform.position : new Vector3(0f, 1000f, 0f);
            Quaternion rot = surfaceObj != null ? surfaceObj.transform.rotation : Quaternion.identity;
            Room surfaceRoom = new(RoomType.Surface, ZoneType.Surface, "Surface", surfaceObj, pos, rot);
            CachedList.Add(surfaceRoom);
            CachedByType[RoomType.Surface] = surfaceRoom;
            CachedByName["Surface"] = surfaceRoom;
            if (surfaceObj != null)
                CachedByGameObject[surfaceObj] = surfaceRoom;
        }

        if (!CachedByType.ContainsKey(RoomType.Pocket))
        {
            PocketDimensionTeleport pdtp = UnityEngine.Object.FindObjectOfType<PocketDimensionTeleport>();
            GameObject pocketObj = pdtp != null ? pdtp.gameObject : GameObject.Find("PocketDimension");
            Vector3 pos = pocketObj != null ? pocketObj.transform.position : new Vector3(0f, -1999f, 0f);
            Quaternion rot = pocketObj != null ? pocketObj.transform.rotation : Quaternion.identity;
            Room pocketRoom = new(RoomType.Pocket, ZoneType.PocketDimension, "Pocket", pocketObj, pos, rot);
            CachedList.Add(pocketRoom);
            CachedByType[RoomType.Pocket] = pocketRoom;
            CachedByName["Pocket"] = pocketRoom;
            if (pocketObj != null)
                CachedByGameObject[pocketObj] = pocketRoom;
        }
    }
#endif
}
