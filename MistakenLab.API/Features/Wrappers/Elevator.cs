using System;
using System.Collections.Generic;

#if SERVER_IS_12 || SERVER_IS_13
using Interactables.Interobjects;
using Interactables.Interobjects.DoorUtils;
#endif
using MistakenLab.API.Enums;

using UnityEngine;

namespace MistakenLab.API.Features.Wrappers;

public class Elevator : IEquatable<Elevator>
{
    private static readonly Dictionary<GameObject, Elevator> Cache = new();

    private static bool isCachePopulated;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
    internal Elevator(global::Lift lift)
    {
        Base = lift;
    }

    public global::Lift Base { get; }
#elif SERVER_IS_12 || SERVER_IS_13
    internal Elevator(ElevatorChamber chamber)
    {
        Base = chamber;
    }

    public ElevatorChamber Base { get; }
#endif

    public static List<Elevator> List
    {
        get
        {
            if (!isCachePopulated)
            {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
                foreach (global::Lift lift in UnityEngine.Object.FindObjectsOfType<global::Lift>())
                {
                    if (lift != null)
                        Get(lift);
                }
#elif SERVER_IS_10 || SERVER_IS_11
                if (global::Lift.Instances != null && global::Lift.Instances.Count > 0)
                {
                    foreach (global::Lift lift in global::Lift.Instances)
                    {
                        if (lift != null)
                            Get(lift);
                    }
                }
                else
                {
                    foreach (global::Lift lift in UnityEngine.Object.FindObjectsOfType<global::Lift>())
                    {
                        if (lift != null)
                            Get(lift);
                    }
                }
#elif SERVER_IS_12 || SERVER_IS_13
                if (ElevatorManager.SpawnedChambers != null && ElevatorManager.SpawnedChambers.Count > 0)
                {
                    foreach (ElevatorChamber chamber in ElevatorManager.SpawnedChambers.Values)
                    {
                        if (chamber != null)
                            Get(chamber);
                    }
                }
                else
                {
                    foreach (ElevatorChamber chamber in UnityEngine.Object.FindObjectsOfType<ElevatorChamber>())
                    {
                        if (chamber != null)
                            Get(chamber);
                    }
                }
#endif
                isCachePopulated = Cache.Count > 0;
            }

            List<Elevator> list = new(Cache.Count);
            foreach (Elevator elevator in Cache.Values)
            {
                if (elevator != null && elevator.Base != null)
                    list.Add(elevator);
            }

            return list;
        }
    }

    public GameObject GameObject => Base != null ? Base.gameObject : null;

    public Transform Transform => Base != null ? Base.transform : null;

    public Vector3 Position => Transform != null ? Transform.position : Vector3.zero;

    public float PositionX => Position.x;

    public float PositionY => Position.y;

    public float PositionZ => Position.z;

    public string Name
    {
        get
        {
            if (Base == null)
                return string.Empty;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7
            return GameObject != null ? GameObject.name : string.Empty;
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
            return !string.IsNullOrEmpty(Base.elevatorName) ? Base.elevatorName : (GameObject != null ? GameObject.name : string.Empty);
#elif SERVER_IS_12 || SERVER_IS_13
            return Base.AssignedGroup.ToString();
#endif
        }
    }

    public ElevatorStatus Status
    {
        get
        {
            if (Base == null)
                return ElevatorStatus.Up;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
            return (ElevatorStatus)(int)Base.status;
#elif SERVER_IS_12 || SERVER_IS_13
            if (!Base.IsReady)
                return ElevatorStatus.Moving;
            return Base.CurrentLevel == 0 ? ElevatorStatus.Down : ElevatorStatus.Up;
#endif
        }
    }

    public bool IsMoving => Status == ElevatorStatus.Moving;

    public bool IsOperative
    {
        get
        {
            if (Base == null)
                return false;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
            return Base.operative && !IsLocked;
#elif SERVER_IS_12 || SERVER_IS_13
            return Base.IsReady && !IsLocked;
#endif
        }
    }

    public bool IsLocked
    {
        get
        {
            if (Base == null)
                return false;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            return Base.locked;
#elif SERVER_IS_10 || SERVER_IS_11
            return Base._locked;
#elif SERVER_IS_12 || SERVER_IS_13
            return Base.ActiveLocks != DoorLockReason.None;
#endif
        }

        set
        {
            if (Base == null)
                return;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            if (value)
                Base.Lock();
            else
                Base.Networklocked = false;
#elif SERVER_IS_10 || SERVER_IS_11
            if (value)
                Base.Lock();
            else
                Base.Network_locked = false;
#elif SERVER_IS_12 || SERVER_IS_13
            if (ElevatorDoor.AllElevatorDoors.TryGetValue(Base.AssignedGroup, out List<ElevatorDoor> doors) && doors != null)
            {
                foreach (ElevatorDoor door in doors)
                {
                    if (door != null)
                        door.ServerChangeLock(DoorLockReason.AdminCommand, value);
                }
            }
#endif
        }
    }

    public static bool operator ==(Elevator left, Elevator right) => Equals(left, right);

    public static bool operator !=(Elevator left, Elevator right) => !Equals(left, right);

    public static Elevator Get(GameObject go)
    {
        if (go == null)
            return null;

        if (Cache.TryGetValue(go, out Elevator cached) && cached != null && cached.Base != null)
            return cached;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        global::Lift component = go.GetComponent<global::Lift>() ?? go.GetComponentInParent<global::Lift>();
        return component != null ? Get(component) : null;
#elif SERVER_IS_12 || SERVER_IS_13
        ElevatorChamber component = go.GetComponent<ElevatorChamber>() ?? go.GetComponentInParent<ElevatorChamber>();
        return component != null ? Get(component) : null;
#endif
    }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
    public static Elevator Get(global::Lift lift)
    {
        if (lift == null)
            return null;

        if (Cache.TryGetValue(lift.gameObject, out Elevator cached) && cached != null)
            return cached;

        Elevator elevator = new(lift);
        Cache[lift.gameObject] = elevator;
        return elevator;
    }
#elif SERVER_IS_12 || SERVER_IS_13
    public static Elevator Get(ElevatorChamber chamber)
    {
        if (chamber == null)
            return null;

        if (Cache.TryGetValue(chamber.gameObject, out Elevator cached) && cached != null)
            return cached;

        Elevator elevator = new(chamber);
        Cache[chamber.gameObject] = elevator;
        return elevator;
    }
#endif

    public static void ClearCache()
    {
        Cache.Clear();
        isCachePopulated = false;
    }

    public bool Use()
    {
        if (Base == null)
            return false;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7
        if (!IsOperative)
            return false;
        Base.UseLift();
        return true;
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        return Base.UseLift();
#elif SERVER_IS_12 || SERVER_IS_13
        int nextLevel = Base.CurrentLevel == 0 ? 1 : 0;
        return ElevatorManager.TrySetDestination(Base.AssignedGroup, nextLevel, false);
#endif
    }

    public void Lock() => IsLocked = true;

    public void Unlock() => IsLocked = false;

    public bool Equals(Elevator other)
    {
        if (ReferenceEquals(null, other))
            return false;
        if (ReferenceEquals(this, other))
            return true;
        return Equals(GameObject, other.GameObject);
    }

    public override bool Equals(object obj) => ReferenceEquals(this, obj) || (obj is Elevator other && Equals(other));

    public override int GetHashCode() => GameObject != null ? GameObject.GetHashCode() : 0;
}
