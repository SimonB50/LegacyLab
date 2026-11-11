using System;
using System.Collections.Generic;
using System.Reflection;

using HarmonyLib;

using UnityEngine;

#if SERVER_GE_11
using LockerBase = MapGeneration.Distributors.Locker;
#else
using LockerBase = global::Locker;
#endif

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// A locker. Available on all versions, but what a locker is differs:
/// <list type="bullet">
/// <item>v5-v7: a search spot with one item and a single "chamber"; open = already searched (taken).</item>
/// <item>v8: a locker with one door.</item>
/// <item>v9+: lockers with several chambers (doors), each opened separately.</item>
/// </list>
/// Opening through this wrapper skips keycard checks.
/// </summary>
public class Locker : IEquatable<Locker>
{
    private static readonly Dictionary<LockerBase, Locker> Cache = new();

#if SERVER_GE_9 && SERVER_LE_10
    // Animator lives in UnityEngine.AnimationModule, which the API does not reference.
    private static readonly FieldInfo DoorAnimatorField = AccessTools.Field(typeof(LockerChamber), "doorAnimator");
#elif SERVER_GE_11
    // SetDoor takes an AudioClip (UnityEngine.AudioModule, not referenced), so it is called through reflection.
    private static readonly MethodInfo SetDoorMethod = AccessTools.Method(typeof(MapGeneration.Distributors.LockerChamber), "SetDoor");
    private static readonly FieldInfo GrantedBeepField = AccessTools.Field(typeof(LockerBase), "_grantedBeep");
#endif

#if SERVER_GE_9 && SERVER_LE_10
    internal Locker(LockerBase locker, int index)
    {
        Base = locker;
        Index = index;
    }

    /// <summary>
    /// Gets the locker's index in <c>LockerManager.singleton.lockers</c> (v9-v10 only).
    /// </summary>
    internal int Index { get; }
#else
    internal Locker(LockerBase locker)
    {
        Base = locker;
    }
#endif

    public LockerBase Base { get; }

    /// <summary>
    /// Gets all lockers on the map.
    /// </summary>
    public static List<Locker> List
    {
        get
        {
            List<Locker> list = new();
#if SERVER_GE_9 && SERVER_LE_10
            LockerManager manager = LockerManager.singleton;
            if (manager == null || manager.lockers == null)
                return list;

            for (int i = 0; i < manager.lockers.Length; i++)
            {
                LockerBase locker = manager.lockers[i];
                if (locker == null || locker.gameObject == null)
                    continue;

                if (!Cache.TryGetValue(locker, out Locker wrapper))
                {
                    wrapper = new Locker(locker, i);
                    Cache[locker] = wrapper;
                }

                list.Add(wrapper);
            }
#else
            foreach (LockerBase locker in UnityEngine.Object.FindObjectsOfType<LockerBase>())
            {
                if (locker != null)
                    list.Add(Get(locker));
            }
#endif
            return list;
        }
    }

    public Transform Transform
    {
        get
        {
#if SERVER_GE_9 && SERVER_LE_10
            // v9-v10 lockers are plain data objects; their "gameObject" field is the locker's Transform.
            return Base?.gameObject;
#else
            return Base != null ? Base.transform : null;
#endif
        }
    }

    public GameObject GameObject => Transform != null ? Transform.gameObject : null;

    public Vector3 Position => Transform != null ? Transform.position : Vector3.zero;

    public float PositionX => Position.x;

    public float PositionY => Position.y;

    public float PositionZ => Position.z;

    public Room Room => Transform != null ? Room.GetByPosition(Position) : null;

    /// <summary>
    /// Gets the number of chambers (doors). v5-v8 lockers have one.
    /// </summary>
    public int ChamberCount
    {
        get
        {
            if (Base == null)
                return 0;

#if SERVER_LE_8
            return 1;
#elif SERVER_LE_10
            return Base.chambers?.Length ?? 0;
#else
            return Base.Chambers?.Length ?? 0;
#endif
        }
    }

    /// <summary>
    /// Gets or sets whether any chamber is open. Setting it opens or closes every chamber.
    /// </summary>
    public bool IsOpen
    {
        get
        {
            for (int i = 0; i < ChamberCount; i++)
            {
                if (IsChamberOpen(i))
                    return true;
            }

            return false;
        }

        set
        {
            for (int i = 0; i < ChamberCount; i++)
                SetChamberOpen(i, value);
        }
    }

    public static bool operator ==(Locker left, Locker right) => Equals(left, right);

    public static bool operator !=(Locker left, Locker right) => !Equals(left, right);

    public static Locker Get(LockerBase locker)
    {
        if (locker == null)
            return null;

        if (Cache.TryGetValue(locker, out Locker cached))
            return cached;

#if SERVER_GE_9 && SERVER_LE_10
        LockerManager manager = LockerManager.singleton;
        int index = manager != null && manager.lockers != null ? Array.IndexOf(manager.lockers, locker) : -1;
        if (index < 0)
            return null;

        Locker wrapper = new(locker, index);
#else
        Locker wrapper = new(locker);
#endif
        Cache[locker] = wrapper;
        return wrapper;
    }

    /// <summary>
    /// Gets the locker closest to a position, within <paramref name="maxDistance"/>.
    /// </summary>
    public static Locker GetClosest(Vector3 position, float maxDistance = 5f)
    {
        Locker best = null;
        float bestDistance = maxDistance;
        foreach (Locker locker in List)
        {
            float distance = Vector3.Distance(locker.Position, position);
            if (distance <= bestDistance)
            {
                best = locker;
                bestDistance = distance;
            }
        }

        return best;
    }

    public static Locker GetClosest(float x, float y, float z, float maxDistance = 5f) => GetClosest(new Vector3(x, y, z), maxDistance);

    public static void ClearCache() => Cache.Clear();

    /// <summary>
    /// Gets whether a chamber is open (v5-v7: whether the search spot was already taken).
    /// </summary>
    public bool IsChamberOpen(int chamber)
    {
        if (Base == null || chamber < 0 || chamber >= ChamberCount)
            return false;

#if SERVER_LE_7
        return Base.isTaken;
#elif SERVER_IS_8
        return Base.isOpen;
#elif SERVER_LE_10
        LockerManager manager = LockerManager.singleton;
        return manager != null && Index < manager.openLockers.Count && (manager.openLockers[Index] & (1 << chamber)) != 0;
#else
        return Base.Chambers[chamber].IsOpen;
#endif
    }

    /// <summary>
    /// Opens or closes a chamber, like a player with access would (sound and animation included; v5-v7: marks the
    /// search spot as taken or available again).
    /// </summary>
    /// <returns>Whether the chamber exists and can be opened.</returns>
    public bool SetChamberOpen(int chamber, bool open)
    {
        if (Base == null || chamber < 0 || chamber >= ChamberCount)
            return false;

#if SERVER_LE_7
        Base.NetworkisTaken = open;
        return true;
#elif SERVER_IS_8
        Base.NetworkisOpen = open;
        return true;
#elif SERVER_LE_10
        LockerManager manager = LockerManager.singleton;
        if (manager == null || Index >= manager.openLockers.Count || DoorAnimatorField?.GetValue(Base.chambers[chamber]) as UnityEngine.Object == null)
            return false;

        if (IsChamberOpen(chamber) == open)
            return true;

        // Same steps as PlayerInteract.CmdUseLocker after a successful check.
        manager.ModifyOpen(Index, chamber, open);
        manager.RpcDoSound(Index, chamber, open);

        bool allClosed = true;
        for (int i = 0; i < Base.chambers.Length; i++)
        {
            if ((manager.openLockers[Index] & (1 << i)) != 0)
            {
                allClosed = false;
                break;
            }
        }

#if SERVER_IS_9
        Base.LockPickups(allClosed);
#else
        Base.LockPickups(!open, (uint)chamber, Base.AnyVirtual && allClosed);
#endif
        return true;
#else
        if (SetDoorMethod == null)
            return false;

        SetDoorMethod.Invoke(Base.Chambers[chamber], new[] { (object)open, GrantedBeepField?.GetValue(Base) });
        Base.RefreshOpenedSyncvar();
        return true;
#endif
    }

    public bool Equals(Locker other) => !ReferenceEquals(null, other) && (ReferenceEquals(this, other) || Base == other.Base);

    public override bool Equals(object obj) => obj is Locker other && Equals(other);

    public override int GetHashCode() => Base != null ? Base.GetHashCode() : 0;
}
