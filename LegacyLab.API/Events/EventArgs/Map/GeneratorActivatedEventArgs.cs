using UnityEngine;

namespace LegacyLab.API.Events.EventArgs.Map;

/// <summary>
/// Raised when an SCP-079 generator finishes activating. Available on v8+. Informational.
/// </summary>
public class GeneratorActivatedEventArgs
{
    public GeneratorActivatedEventArgs(Vector3 position)
    {
        Position = position;
    }

    /// <summary>
    /// Gets the position of the generator.
    /// </summary>
    public Vector3 Position { get; }

    public float PositionX => Position.x;

    public float PositionY => Position.y;

    public float PositionZ => Position.z;
}
