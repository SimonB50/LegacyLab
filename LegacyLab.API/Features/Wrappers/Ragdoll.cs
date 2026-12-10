using System;
using System.Collections.Generic;

using LegacyLab.API.Enums;

using UnityEngine;

#if SERVER_LE_8
using UnityEngine.Networking;
#else
using Mirror;
#endif

#if SERVER_GE_13
using RagdollBase = PlayerRoles.Ragdolls.BasicRagdoll;
#elif SERVER_IS_12
using RagdollBase = global::BasicRagdoll;
#else
using RagdollBase = global::Ragdoll;
#endif

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// A dead player's body. Available on all versions.
/// </summary>
/// <remarks>
/// What the game stores per body differs: <see cref="Nickname"/> on v9 comes from the owner (null after they left),
/// and <see cref="Role"/> on v9-v10 is found from the body model (v9: roles sharing a model, e.g. MTF ranks, report
/// the first of them).
/// </remarks>
public class Ragdoll : IEquatable<Ragdoll>
{
    private static readonly Dictionary<RagdollBase, Ragdoll> Cache = new();

    internal Ragdoll(RagdollBase ragdoll)
    {
        Base = ragdoll;
    }

    public RagdollBase Base { get; }

    /// <summary>
    /// Gets all bodies currently on the map.
    /// </summary>
    public static List<Ragdoll> List
    {
        get
        {
            List<Ragdoll> list = new();
            foreach (RagdollBase ragdoll in UnityEngine.Object.FindObjectsOfType<RagdollBase>())
            {
                if (ragdoll != null)
                    list.Add(Get(ragdoll));
            }

            return list;
        }
    }

    public GameObject GameObject => Base != null ? Base.gameObject : null;

    public Vector3 Position => Base != null ? Base.transform.position : Vector3.zero;

    public float PositionX => Position.x;

    public float PositionY => Position.y;

    public float PositionZ => Position.z;

    public Quaternion Rotation => Base != null ? Base.transform.rotation : Quaternion.identity;

    public Room Room => Base != null ? Room.GetByPosition(Position) : null;

    /// <summary>
    /// Gets the player the body belongs to, or <see langword="null"/> if they left.
    /// </summary>
    public Player Owner
    {
        get
        {
            if (Base == null)
                return null;

#if SERVER_LE_7
            return Player.Get(Base.owner.ownerHLAPI_id);
#elif SERVER_LE_10
            return Player.Get(Base.owner.PlayerId);
#else
            return Player.Get(Base.Info.OwnerHub);
#endif
        }
    }

    /// <summary>
    /// Gets the nickname shown on the body.
    /// </summary>
    public string Nickname
    {
        get
        {
            if (Base == null)
                return null;

#if SERVER_LE_8
            return Base.owner.steamClientName;
#elif SERVER_IS_9
            return Owner?.Nickname;
#elif SERVER_IS_10
            return Base.owner.Nick;
#else
            return Base.Info.Nickname;
#endif
        }
    }

    /// <summary>
    /// Gets the role the player had when they died (<see cref="Enums.RoleType.None"/> if unknown).
    /// </summary>
    public Enums.RoleType Role
    {
        get
        {
            if (Base == null)
                return Enums.RoleType.None;

#if SERVER_LE_8
            return Enums.RoleType.Of(Base.owner.charclass);
#elif SERVER_LE_10
            return FindRoleByModel();
#else
            return Enums.RoleType.Of(Base.Info.RoleType);
#endif
        }
    }

    /// <summary>
    /// Gets what killed the player.
    /// </summary>
    public DamageType DamageType
    {
        get
        {
            if (Base == null)
                return DamageType.None;

#if SERVER_LE_8
            return DamageType.FromHitInfo(Base.owner.deathCause);
#elif SERVER_LE_10
            return DamageType.FromHitInfo(Base.owner.DeathCause);
#else
            return DamageType.FromHandler(Base.Info.Handler);
#endif
        }
    }

    public static bool operator ==(Ragdoll left, Ragdoll right) => Equals(left, right);

    public static bool operator !=(Ragdoll left, Ragdoll right) => !Equals(left, right);

    public static Ragdoll Get(RagdollBase ragdoll)
    {
        if (ragdoll == null)
            return null;

        if (Cache.TryGetValue(ragdoll, out Ragdoll cached))
            return cached;

        if (Cache.Count > 256)
            ClearCache();

        Ragdoll wrapper = new(ragdoll);
        Cache[ragdoll] = wrapper;
        return wrapper;
    }

    public static Ragdoll Get(GameObject gameObject)
    {
        RagdollBase ragdoll = gameObject != null ? gameObject.GetComponentInParent<RagdollBase>() : null;
        return ragdoll != null ? Get(ragdoll) : null;
    }

    /// <summary>
    /// Gets the bodies of a player.
    /// </summary>
    public static List<Ragdoll> GetBy(Player owner)
    {
        List<Ragdoll> list = new();
        if (owner == null)
            return list;

        foreach (Ragdoll ragdoll in List)
        {
            if (ragdoll.Owner == owner)
                list.Add(ragdoll);
        }

        return list;
    }

    public static void ClearCache()
    {
        List<RagdollBase> dead = new();
        foreach (RagdollBase key in Cache.Keys)
        {
            if (key == null)
                dead.Add(key);
        }

        foreach (RagdollBase key in dead)
            Cache.Remove(key);
    }

    /// <summary>
    /// Removes the body from the map.
    /// </summary>
    public void Destroy()
    {
        if (Base != null)
            NetworkServer.Destroy(Base.gameObject);
    }

    public bool Equals(Ragdoll other) => !ReferenceEquals(null, other) && (ReferenceEquals(this, other) || Base == other.Base);

    public override bool Equals(object obj) => obj is Ragdoll other && Equals(other);

    public override int GetHashCode() => Base != null ? Base.GetHashCode() : 0;

#if SERVER_GE_9 && SERVER_LE_10
    private Enums.RoleType FindRoleByModel()
    {
        CharacterClassManager ccm = PlayerManager.localPlayer != null ? PlayerManager.localPlayer.GetComponent<CharacterClassManager>() : null;
        if (ccm == null || ccm.Classes == null)
            return Enums.RoleType.None;

#if SERVER_IS_10
        // v10 stores the role's full name on the body.
        foreach (Role role in ccm.Classes)
        {
            if (role != null && !string.IsNullOrEmpty(role.fullName) && role.fullName == Base.owner.FullName)
                return Enums.RoleType.Of(role.roleId);
        }
#endif

        // The body is an instance of the role's ragdoll prefab ("<prefab>(Clone)").
        string name = Base.gameObject.name;
        foreach (Role role in ccm.Classes)
        {
            if (role?.model_ragdoll != null && name.StartsWith(role.model_ragdoll.name, StringComparison.Ordinal))
                return Enums.RoleType.Of(role.roleId);
        }

        return Enums.RoleType.None;
    }
#endif
}
