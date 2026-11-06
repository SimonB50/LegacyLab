using System;
using System.Collections.Generic;

using UnityEngine;

namespace MistakenLab.API.Features.Wrappers;

public class TeslaGate : IEquatable<TeslaGate>
{
    private static readonly Dictionary<GameObject, TeslaGate> Cache = new();

    private static bool isCachePopulated;

    internal TeslaGate(global::TeslaGate teslaGate)
    {
        Base = teslaGate;
    }

    public global::TeslaGate Base { get; }

    public static List<TeslaGate> List
    {
        get
        {
            if (!isCachePopulated)
            {
                foreach (global::TeslaGate gate in UnityEngine.Object.FindObjectsOfType<global::TeslaGate>())
                {
                    if (gate != null)
                        Get(gate);
                }

                isCachePopulated = Cache.Count > 0;
            }

            List<TeslaGate> list = new(Cache.Count);
            foreach (TeslaGate gate in Cache.Values)
            {
                if (gate != null && gate.Base != null)
                    list.Add(gate);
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

    public Quaternion Rotation => Transform != null ? Transform.rotation : Quaternion.identity;

    public bool InProgress
    {
        get
        {
            if (Base == null)
                return false;

#if SERVER_IS_5
            return Base.animInProgress;
#elif SERVER_IS_6
            return false;
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            return Base.inProgress;
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return Base.InProgress;
#endif
        }
    }

    public float InactiveTime
    {
        get
        {
#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return Base != null ? Base.InactiveTime : 0f;
#else
            return 0f;
#endif
        }

        set
        {
#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (Base != null)
                Base.NetworkInactiveTime = value;
#endif
        }
    }

    public static bool operator ==(TeslaGate left, TeslaGate right) => Equals(left, right);

    public static bool operator !=(TeslaGate left, TeslaGate right) => !Equals(left, right);

    public static TeslaGate Get(GameObject go)
    {
        if (go == null)
            return null;

        if (Cache.TryGetValue(go, out TeslaGate cached) && cached != null && cached.Base != null)
            return cached;

        global::TeslaGate component = go.GetComponent<global::TeslaGate>() ?? go.GetComponentInParent<global::TeslaGate>();
        return component != null ? Get(component) : null;
    }

    public static TeslaGate Get(global::TeslaGate teslaGate)
    {
        if (teslaGate == null)
            return null;

        if (Cache.TryGetValue(teslaGate.gameObject, out TeslaGate cached) && cached != null)
            return cached;

        TeslaGate gate = new(teslaGate);
        Cache[teslaGate.gameObject] = gate;
        return gate;
    }

    public static void ClearCache()
    {
        Cache.Clear();
        isCachePopulated = false;
    }

    public void Trigger(bool isInstant = false)
    {
        if (Base == null)
            return;

#if SERVER_IS_5
        Base.Trigger(false, null);
#elif SERVER_IS_7
        Base.CallRpcPlayAnimation();
#elif SERVER_IS_8
        if (isInstant)
            Base.CallRpcInstantBurst();
        else
            Base.CallRpcPlayAnimation();
#elif SERVER_IS_9
        if (isInstant)
            Base.RpcInstantBurst();
        else
            Base.RpcPlayAnimation();
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        if (isInstant)
            Base.RpcInstantBurst();
        else
            Base.ServerSideCode();
#endif
    }

    public bool IsPlayerInRange(Player player)
    {
        if (Base == null || player == null || player.GameObject == null || !player.IsAlive)
            return false;

#if SERVER_IS_5
        return Vector3.Distance(Position, player.Position) <= 5f;
#elif SERVER_IS_6
        return false;
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        return Vector3.Distance(Position, player.Position) < Base.sizeOfTrigger;
#elif SERVER_IS_10
        ReferenceHub hub = ReferenceHub.GetHub(player.GameObject);
        return hub != null && Base.PlayerInRange(hub);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        return player.ReferenceHub != null && Base.PlayerInRange(player.ReferenceHub);
#endif
    }

    public bool Equals(TeslaGate other)
    {
        if (ReferenceEquals(null, other))
            return false;
        if (ReferenceEquals(this, other))
            return true;
        return Equals(GameObject, other.GameObject);
    }

    public override bool Equals(object obj) => ReferenceEquals(this, obj) || (obj is TeslaGate other && Equals(other));

    public override int GetHashCode() => GameObject != null ? GameObject.GetHashCode() : 0;
}
