namespace MistakenLab.API.Enums;

/// <summary>
/// Facility zones in SCP: Secret Laboratory.
/// </summary>
public enum ZoneType
{
    /// <summary>
    /// Unknown or unassigned zone.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Light Containment Zone.
    /// </summary>
    LightContainment = 1,

    /// <summary>
    /// Heavy Containment Zone.
    /// </summary>
    HeavyContainment = 2,

    /// <summary>
    /// Entrance Zone.
    /// </summary>
    Entrance = 3,

    /// <summary>
    /// Surface Zone / Facility exterior.
    /// </summary>
    Surface = 4,

    /// <summary>
    /// Pocket Dimension (SCP-106).
    /// </summary>
    PocketDimension = 5,
}
