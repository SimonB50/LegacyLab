using UnityEngine;

namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// Raised on the server when a player spawns as an alive role at a spawnpoint; <see cref="Position"/> can be changed.
/// Available on v6+.
/// </summary>
/// <remarks>
/// Raised after <see cref="PlayerChangingRoleEventArgs"/> (cancel a spawn there). Not raised for "lite" role changes that
/// keep the player in place, nor on v5, where the client picks its own spawnpoint.
/// </remarks>
public class PlayerSpawningEventArgs
{
    public PlayerSpawningEventArgs(Features.Wrappers.Player player, Enums.RoleType role, Vector3 position)
    {
        Player = player;
        Role = role ?? Enums.RoleType.None;
        Position = position;
        OriginalPosition = position;
    }

    public Features.Wrappers.Player Player { get; }

    /// <summary>
    /// Gets the role the player spawns as.
    /// </summary>
    public Enums.RoleType Role { get; }

    /// <summary>
    /// Gets or sets the spawn position.
    /// </summary>
    public Vector3 Position { get; set; }

    /// <summary>
    /// Gets or sets the X coordinate of <see cref="Position"/> (for plugins that do not reference UnityEngine).
    /// </summary>
    public float PositionX
    {
        get => Position.x;
        set => Position = new Vector3(value, Position.y, Position.z);
    }

    /// <summary>
    /// Gets or sets the Y coordinate of <see cref="Position"/>.
    /// </summary>
    public float PositionY
    {
        get => Position.y;
        set => Position = new Vector3(Position.x, value, Position.z);
    }

    /// <summary>
    /// Gets or sets the Z coordinate of <see cref="Position"/>.
    /// </summary>
    public float PositionZ
    {
        get => Position.z;
        set => Position = new Vector3(Position.x, Position.y, value);
    }

    /// <summary>
    /// Gets the position chosen by the game.
    /// </summary>
    public Vector3 OriginalPosition { get; }
}
