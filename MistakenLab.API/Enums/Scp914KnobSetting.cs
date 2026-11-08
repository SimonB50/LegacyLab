namespace MistakenLab.API.Enums;

/// <summary>
/// Represents the knob settings of SCP-914.
/// </summary>
public enum Scp914KnobSetting : byte
{
    /// <summary>
    /// Rough setting (destroys or heavily downgrades items).
    /// </summary>
    Rough = 0,

    /// <summary>
    /// Coarse setting (downgrades items).
    /// </summary>
    Coarse = 1,

    /// <summary>
    /// 1:1 setting (exchanges items for equivalents of the same tier).
    /// </summary>
    OneToOne = 2,

    /// <summary>
    /// Fine setting (upgrades items by one tier).
    /// </summary>
    Fine = 3,

    /// <summary>
    /// Very Fine setting (heavily upgrades items or produces special outcomes).
    /// </summary>
    VeryFine = 4,
}
