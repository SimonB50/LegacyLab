using LegacyLab.API.Enums;

using UnityEngine;

namespace LegacyLab.API.Events.EventArgs.Map;

/// <summary>
/// Raised on the server when a frag or flash grenade explodes. Available on all versions.
/// </summary>
/// <remarks>
/// What <see cref="IsAllowed"/> = <see langword="false"/> prevents depends on the version: on v5-v12 the clients play the
/// explosion visuals themselves, so only the server-side effects are cancelled (damage, destroyed doors/windows, chained
/// grenades, blinding); on v13 the grenade is removed without exploding at all.
/// </remarks>
public class ExplodingGrenadeEventArgs
{
    public ExplodingGrenadeEventArgs(Features.Wrappers.Player thrower, Enums.RoleType throwerRole, Vector3 position, GrenadeType type)
    {
        Thrower = thrower;
        ThrowerRole = throwerRole ?? Enums.RoleType.None;
        Position = position;
        Type = type;
    }

    /// <summary>
    /// Gets the player who threw the grenade, or <see langword="null"/> if unknown (always on v5, which only passes the
    /// thrower's role, or when the thrower left).
    /// </summary>
    public Features.Wrappers.Player Thrower { get; }

    /// <summary>
    /// Gets the role of the thrower when known (on v5 the only information about the thrower).
    /// </summary>
    public Enums.RoleType ThrowerRole { get; }

    public Vector3 Position { get; }

    public float PositionX => Position.x;

    public float PositionY => Position.y;

    public float PositionZ => Position.z;

    public GrenadeType Type { get; }

    public bool IsAllowed { get; set; } = true;
}
