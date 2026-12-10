using System;
using System.Collections.Generic;
using System.Linq;

using LegacyLab.API.Enums;
using UnityEngine;

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// Cross-version facility map wrapper.
/// Provides access to map seed, rooms, zone lookups, and world cleanup methods.
/// </summary>
public static partial class Map
{
    /// <summary>
    /// Gets the current map seed.
    /// </summary>
    public static int Seed
    {
        get
        {
#if SERVER_GE_10
            return MapGeneration.SeedSynchronizer.Seed;
#else
            GameObject host = PlayerManager.localPlayer != null ? PlayerManager.localPlayer : GameObject.Find("Host");
            if (host != null)
            {
                RandomSeedSync hostSync = host.GetComponent<RandomSeedSync>();
                if (hostSync != null && hostSync.seed != -1)
                    return hostSync.seed;
            }

            RandomSeedSync[] syncs = UnityEngine.Object.FindObjectsOfType<RandomSeedSync>();
            if (syncs != null)
            {
                for (int i = 0; i < syncs.Length; i++)
                {
                    if (syncs[i] != null && syncs[i].seed != -1)
                        return syncs[i].seed;
                }
            }

            return 0;
#endif
        }
    }

    /// <summary>
    /// Gets all generated rooms in the facility.
    /// </summary>
    public static List<Room> Rooms => Room.List;

    /// <summary>
    /// Gets a room by its <see cref="RoomType"/>.
    /// </summary>
    public static Room GetRoom(RoomType type) => Room.Get(type);

    /// <summary>
    /// Gets a room by its label or name.
    /// </summary>
    public static Room GetRoom(string name) => Room.Get(name);

    /// <summary>
    /// Gets the room at the specified world position.
    /// </summary>
    public static Room GetRoomAt(Vector3 position) => Room.GetByPosition(position);

    /// <summary>
    /// Gets the room at the specified world coordinates.
    /// </summary>
    public static Room GetRoomAt(float x, float y, float z) => Room.GetByPosition(x, y, z);

    /// <summary>
    /// Resolves the facility zone at the specified world position.
    /// </summary>
    public static ZoneType GetZone(Vector3 position)
    {
        Room room = Room.GetByPosition(position);
        if (room != null && room.Zone != ZoneType.Unknown)
            return room.Zone;

#if SERVER_GE_14
        // v14 moved the surface and the pocket dimension, so the height ranges below no longer apply.
        return MapGeneration.RoomUtils.GetZone(position) switch
        {
            MapGeneration.FacilityZone.LightContainment => ZoneType.LightContainment,
            MapGeneration.FacilityZone.HeavyContainment => ZoneType.HeavyContainment,
            MapGeneration.FacilityZone.Entrance => ZoneType.Entrance,
            MapGeneration.FacilityZone.Surface => ZoneType.Surface,
            _ => ZoneType.Unknown,
        };
#else
        if (position.y > 900f)
            return ZoneType.Surface;

        if (position.y < -1500f)
            return ZoneType.PocketDimension;

        if (position.y > -200f && position.y < 200f)
            return ZoneType.LightContainment;

        if (position.y > -1200f && position.y < -800f)
            return ZoneType.HeavyContainment;

        return ZoneType.Unknown;
#endif
    }

    /// <summary>
    /// Destroys all item pickups across the map.
    /// </summary>
    public static int ClearPickups() => Pickup.ClearAll();

    /// <summary>
    /// Destroys all item pickups of the specified item type across the map.
    /// </summary>
    public static int ClearPickups(Enums.ItemType type) => Pickup.ClearAll(type);

    /// <summary>
    /// Despawns and cleans up all player ragdolls across the facility.
    /// </summary>
    public static int ClearRagdolls()
    {
        int destroyed = 0;

#if SERVER_GE_13
        PlayerRoles.Ragdolls.BasicRagdoll[] ragdolls = PlayerRoles.Ragdolls.RagdollManager.AllRagdolls.ToArray();
        for (int i = 0; i < ragdolls.Length; i++)
        {
            if (ragdolls[i] != null && ragdolls[i].gameObject != null)
            {
                Mirror.NetworkServer.Destroy(ragdolls[i].gameObject);
                destroyed++;
            }
        }
#elif SERVER_IS_12
        global::BasicRagdoll[] ragdolls = UnityEngine.Object.FindObjectsOfType<global::BasicRagdoll>();
        for (int i = 0; i < ragdolls.Length; i++)
        {
            if (ragdolls[i] != null && ragdolls[i].gameObject != null)
            {
                Mirror.NetworkServer.Destroy(ragdolls[i].gameObject);
                destroyed++;
            }
        }
#elif SERVER_GE_9 && SERVER_LE_11
        global::Ragdoll[] ragdolls = UnityEngine.Object.FindObjectsOfType<global::Ragdoll>();
        for (int i = 0; i < ragdolls.Length; i++)
        {
            if (ragdolls[i] != null && ragdolls[i].gameObject != null)
            {
                Mirror.NetworkServer.Destroy(ragdolls[i].gameObject);
                destroyed++;
            }
        }
#else
        global::Ragdoll[] ragdolls = UnityEngine.Object.FindObjectsOfType<global::Ragdoll>();
        for (int i = 0; i < ragdolls.Length; i++)
        {
            if (ragdolls[i] != null && ragdolls[i].gameObject != null)
            {
                UnityEngine.Networking.NetworkServer.Destroy(ragdolls[i].gameObject);
                destroyed++;
            }
        }
#endif

        return destroyed;
    }
}
