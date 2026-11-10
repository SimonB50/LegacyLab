using LegacyLab.API.Enums;

using UnityEngine;

namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// Raised before a player uses an SCP-079 generator. Available on v8+ (generators do not exist before v8).
/// </summary>
public class PlayerInteractingGeneratorEventArgs
{
    public PlayerInteractingGeneratorEventArgs(Features.Wrappers.Player player, GeneratorAction action, Vector3 position)
    {
        Player = player;
        Action = action;
        Position = position;
    }

    public Features.Wrappers.Player Player { get; }

    /// <summary>
    /// Gets what the player is doing.
    /// </summary>
    public GeneratorAction Action { get; }

    /// <summary>
    /// Gets the position of the generator.
    /// </summary>
    public Vector3 Position { get; }

    public float PositionX => Position.x;

    public float PositionY => Position.y;

    public float PositionZ => Position.z;

    public bool IsAllowed { get; set; } = true;
}
