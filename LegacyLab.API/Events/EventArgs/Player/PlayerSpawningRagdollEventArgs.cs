using LegacyLab.API.Enums;

using UnityEngine;

namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// Raised before the body (ragdoll) of a player who died is spawned. Available on all versions.
/// </summary>
/// <remarks>
/// Setting <see cref="IsAllowed"/> to <see langword="false"/> leaves no body (round statistics such as SCP kills are
/// still counted). Without a body, SCP-049 cannot revive the player. Only death ragdolls are reported (not e.g. the
/// decoy bodies SCP-3114 spawns on v13).
/// </remarks>
public class PlayerSpawningRagdollEventArgs
{
    public PlayerSpawningRagdollEventArgs(Features.Wrappers.Player player, Enums.RoleType role, Vector3 position, DamageType damageType)
    {
        Player = player;
        Role = role ?? Enums.RoleType.None;
        Position = position;
        DamageType = damageType ?? DamageType.None;
    }

    /// <summary>
    /// Gets the player who died, or <see langword="null"/> if they already left.
    /// </summary>
    public Features.Wrappers.Player Player { get; }

    /// <summary>
    /// Gets the role the body is of.
    /// </summary>
    public Enums.RoleType Role { get; }

    /// <summary>
    /// Gets where the body is created.
    /// </summary>
    public Vector3 Position { get; }

    public float PositionX => Position.x;

    public float PositionY => Position.y;

    public float PositionZ => Position.z;

    /// <summary>
    /// Gets the cause of death.
    /// </summary>
    public DamageType DamageType { get; }

    public bool IsAllowed { get; set; } = true;
}
