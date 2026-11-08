using System;
using System.Collections.Generic;

#if SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using Interactables.Interobjects.DoorUtils;
#endif
using UnityEngine;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
using UnityEngine.Networking;
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using Mirror;
#endif

namespace MistakenLab.API.Features.Wrappers;

public class Door : IEquatable<Door>
{
    private static readonly Dictionary<GameObject, Door> Cache = new();

    private static bool isCachePopulated;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
    public global::Door Base { get; }

    internal Door(global::Door door)
    {
        this.Base = door;
    }
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public DoorVariant Base { get; }

    internal Door(DoorVariant door)
    {
        this.Base = door;
    }
#endif

    public GameObject GameObject => this.Base != null ? this.Base.gameObject : null;

    public NetworkIdentity NetworkIdentity => this.Base != null ? this.Base.GetComponent<NetworkIdentity>() : null;

    public Transform Transform => this.Base != null ? this.Base.transform : null;

    public Vector3 Position => this.Transform != null ? this.Transform.position : Vector3.zero;

    public float PositionX => this.Position.x;

    public float PositionY => this.Position.y;

    public float PositionZ => this.Position.z;

    public Quaternion Rotation => this.Transform != null ? this.Transform.rotation : Quaternion.identity;

    public string Name => this.GameObject != null ? this.GameObject.name : string.Empty;

    public bool IsOpen
    {
        get
        {
            if (this.Base == null)
            {
                return false;
            }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            return this.Base.isOpen;
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return this.Base.TargetState;
#endif
        }

        set
        {
            if (this.Base == null)
            {
                return;
            }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            this.Base.SetState(value);
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            this.Base.NetworkTargetState = value;
#endif
        }
    }

    public bool IsLocked
    {
        get
        {
            if (this.Base == null)
            {
                return false;
            }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            return this.Base.locked;
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return this.Base.ActiveLocks > 0;
#endif
        }

        set
        {
            if (this.Base == null)
            {
                return;
            }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            this.Base.Networklocked = value;
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            this.Base.ServerChangeLock(DoorLockReason.AdminCommand, value);
#endif
        }
    }

    public bool IsDestroyed
    {
        get
        {
            if (this.Base == null)
            {
                return false;
            }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            return this.Base.destroyed;
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (this.Base is IDamageableDoor damageable)
            {
                return damageable.IsDestroyed;
            }

            return false;
#endif
        }
    }

    public static List<Door> List
    {
        get
        {
            if (!isCachePopulated)
            {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
                foreach (global::Door door in UnityEngine.Object.FindObjectsOfType<global::Door>())
                {
                    if (door != null)
                    {
                        Get(door);
                    }
                }
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
                foreach (DoorVariant door in UnityEngine.Object.FindObjectsOfType<DoorVariant>())
                {
                    if (door != null)
                    {
                        Get(door);
                    }
                }
#endif
                isCachePopulated = Cache.Count > 0;
            }

            List<Door> list = new(Cache.Count);
            foreach (Door door in Cache.Values)
            {
                if (door != null && door.Base != null)
                {
                    list.Add(door);
                }
            }

            return list;
        }
    }

    public static Door Get(GameObject go)
    {
        if (go == null)
        {
            return null;
        }

        if (Cache.TryGetValue(go, out Door cached) && cached != null && cached.Base != null)
        {
            return cached;
        }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        global::Door component = go.GetComponent<global::Door>();
        if (component == null)
        {
            component = go.GetComponentInParent<global::Door>();
        }

        if (component == null)
        {
            return null;
        }

        Door door = new(component);
        Cache[component.gameObject] = door;
        return door;
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        DoorVariant component = go.GetComponent<DoorVariant>();
        if (component == null)
        {
            component = go.GetComponentInParent<DoorVariant>();
        }

        if (component == null)
        {
            return null;
        }

        Door door = new(component);
        Cache[component.gameObject] = door;
        return door;
#endif
    }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
    public static Door Get(global::Door door)
    {
        if (door == null)
        {
            return null;
        }

        if (Cache.TryGetValue(door.gameObject, out Door cached) && cached != null)
        {
            return cached;
        }

        Door d = new(door);
        Cache[door.gameObject] = d;
        return d;
    }
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public static Door Get(DoorVariant door)
    {
        if (door == null)
        {
            return null;
        }

        if (Cache.TryGetValue(door.gameObject, out Door cached) && cached != null)
        {
            return cached;
        }

        Door d = new(door);
        Cache[door.gameObject] = d;
        return d;
    }
#endif

    public static void ClearCache()
    {
        Cache.Clear();
        isCachePopulated = false;
    }

    public void Open() => this.IsOpen = true;

    public void Close() => this.IsOpen = false;

    public void Toggle() => this.IsOpen = !this.IsOpen;

    public void Lock() => this.IsLocked = true;

    public void Unlock() => this.IsLocked = false;

    public void Destroy()
    {
        if (this.Base == null)
        {
            return;
        }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        this.Base.DestroyDoor(true);
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        if (this.Base is IDamageableDoor damageable)
        {
            damageable.ServerDamage(float.MaxValue, DoorDamageType.ServerCommand);
        }
#endif
    }

    public void SendFakeState(bool isOpen, Player receiver)
    {
        if (this.Base == null || this.NetworkIdentity == null || receiver?.Connection == null)
        {
            return;
        }

#if SERVER_IS_5 || SERVER_IS_6
        bool realState = this.Base.isOpen;
        NetworkHelper.SendFakeSyncVars(
            this.NetworkIdentity,
            this.Base,
            () => this.Base.isOpen = isOpen,
            () => this.Base.isOpen = realState,
            receiver,
            1U);
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        bool realState = this.Base.isOpen;
        NetworkHelper.SendFakeSyncVars(
            this.NetworkIdentity,
            this.Base,
            () => this.Base.isOpen = isOpen,
            () => this.Base.isOpen = realState,
            receiver,
            2U);
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        bool realState = this.Base.TargetState;
        NetworkHelper.SendFakeSyncVars(
            this.NetworkIdentity,
            this.Base,
            () => this.Base.TargetState = isOpen,
            () => this.Base.TargetState = realState,
            receiver);
#endif
    }

    public void SendFakeState(bool isOpen, IEnumerable<Player> receivers = null)
    {
        IEnumerable<Player> targets = receivers ?? Player.List;
        foreach (Player receiver in targets)
        {
            if (receiver != null)
            {
                this.SendFakeState(isOpen, receiver);
            }
        }
    }

    public void SendFakeLock(bool isLocked, Player receiver)
    {
        if (this.Base == null || this.NetworkIdentity == null || receiver?.Connection == null)
        {
            return;
        }

#if SERVER_IS_5 || SERVER_IS_6
        bool realLocked = this.Base.locked;
        NetworkHelper.SendFakeSyncVars(
            this.NetworkIdentity,
            this.Base,
            () => this.Base.locked = isLocked,
            () => this.Base.locked = realLocked,
            receiver,
            2U);
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        bool realLocked = this.Base.locked;
        NetworkHelper.SendFakeSyncVars(
            this.NetworkIdentity,
            this.Base,
            () => this.Base.locked = isLocked,
            () => this.Base.locked = realLocked,
            receiver,
            4U);
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        ushort realLocks = this.Base.ActiveLocks;
        NetworkHelper.SendFakeSyncVars(
            this.NetworkIdentity,
            this.Base,
            () => this.Base.ActiveLocks = isLocked ? (ushort)1 : (ushort)0,
            () => this.Base.ActiveLocks = realLocks,
            receiver);
#endif
    }

    public void SendFakeLock(bool isLocked, IEnumerable<Player> receivers = null)
    {
        IEnumerable<Player> targets = receivers ?? Player.List;
        foreach (Player receiver in targets)
        {
            if (receiver != null)
            {
                this.SendFakeLock(isLocked, receiver);
            }
        }
    }

    public void Resync(Player receiver)
    {
        if (receiver?.Connection == null)
        {
            return;
        }

        this.SendFakeState(this.IsOpen, receiver);
        this.SendFakeLock(this.IsLocked, receiver);
    }

    public void Resync(IEnumerable<Player> receivers = null)
    {
        IEnumerable<Player> targets = receivers ?? Player.List;
        foreach (Player receiver in targets)
        {
            if (receiver != null)
            {
                this.Resync(receiver);
            }
        }
    }

    public void ResyncToAll() => this.Resync((IEnumerable<Player>)null);

    public bool Equals(Door other)
    {
        if (ReferenceEquals(null, other))
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Equals(this.GameObject, other.GameObject);
    }

    public override bool Equals(object obj)
    {
        return ReferenceEquals(this, obj) || (obj is Door other && this.Equals(other));
    }

    public override int GetHashCode()
    {
        return this.GameObject != null ? this.GameObject.GetHashCode() : 0;
    }

    public static bool operator ==(Door left, Door right) => Equals(left, right);

    public static bool operator !=(Door left, Door right) => !Equals(left, right);
}
