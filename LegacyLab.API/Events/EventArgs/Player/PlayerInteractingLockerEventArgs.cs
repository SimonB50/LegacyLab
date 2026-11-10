using UnityEngine;

namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// Raised before a player uses a locker. Available on all versions.
/// </summary>
/// <remarks>
/// v5-v7: taking the single item out of an old item locker; v8: opening an old locker; v9+: opening/closing a chamber
/// of a locker (weapon lockers, SCP pedestals, ...). Raised after the game's range/cooldown checks.
/// </remarks>
public class PlayerInteractingLockerEventArgs
{
    public PlayerInteractingLockerEventArgs(Features.Wrappers.Player player, int chamber, Vector3 position)
    {
        Player = player;
        Chamber = chamber;
        Position = position;
    }

    public Features.Wrappers.Player Player { get; }

    /// <summary>
    /// Gets the index of the chamber (door) used, or <c>-1</c> on v5-v8 where lockers have no chambers.
    /// </summary>
    public int Chamber { get; }

    /// <summary>
    /// Gets the position of the locker.
    /// </summary>
    public Vector3 Position { get; }

    public float PositionX => Position.x;

    public float PositionY => Position.y;

    public float PositionZ => Position.z;

    public bool IsAllowed { get; set; } = true;
}
