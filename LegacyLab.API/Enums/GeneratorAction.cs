namespace LegacyLab.API.Enums;

/// <summary>
/// What a player does with an SCP-079 generator.
/// </summary>
public enum GeneratorAction
{
    /// <summary>
    /// Unlocking (with a keycard), opening or closing the generator's door.
    /// </summary>
    Door = 0,

    /// <summary>
    /// Starting the generator: inserting the tablet (v8-v10) or pulling the lever (v11+).
    /// </summary>
    Activate = 1,

    /// <summary>
    /// Stopping the generator: ejecting the tablet (v8-v10) or the lever/cancel button while it runs (v11+).
    /// </summary>
    Deactivate = 2,
}
