using System;

namespace LegacyLab.API.Features;

/// <summary>
/// Declares the game versions on which a feature, member or event works. Members without it work on every version.
/// </summary>
/// <remarks>
/// LegacyLab puts it on every version-limited event of the <c>*Events</c> classes and on each <see cref="Enums.GameFeature"/>;
/// read it with <see cref="VersionSupport.GetRange(System.Reflection.MemberInfo)"/>. Plugins may use it on their own
/// members as well.
/// </remarks>
[AttributeUsage(
    AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Method | AttributeTargets.Property
    | AttributeTargets.Field | AttributeTargets.Event | AttributeTargets.Constructor,
    Inherited = false)]
public sealed class SupportedVersionsAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SupportedVersionsAttribute"/> class for <paramref name="min"/> and
    /// every newer version (<c>v9+</c>).
    /// </summary>
    /// <param name="min">The oldest supported version.</param>
    public SupportedVersionsAttribute(int min)
    {
        Min = min;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SupportedVersionsAttribute"/> class for the versions from
    /// <paramref name="min"/> to <paramref name="max"/> (both inclusive).
    /// </summary>
    /// <param name="min">The oldest supported version.</param>
    /// <param name="max">The newest supported version.</param>
    public SupportedVersionsAttribute(int min, int max)
    {
        Min = min;
        Max = max;
    }

    /// <summary>
    /// Gets the oldest supported version.
    /// </summary>
    public int Min { get; }

    /// <summary>
    /// Gets the newest supported version; 0 when every newer version is supported.
    /// </summary>
    public int Max { get; }

    /// <summary>
    /// Gets or sets versions inside <see cref="Min"/>..<see cref="Max"/> that are not supported.
    /// </summary>
    public int[] Except { get; set; }

    /// <summary>
    /// Gets or sets a short hint shown with the "not supported" warning, e.g. <c>v12+ use tokens</c>.
    /// </summary>
    public string Note { get; set; }

    /// <summary>
    /// Gets the supported versions as a <see cref="VersionRange"/>.
    /// </summary>
    public VersionRange Range => (Max <= 0 ? VersionRange.From(Min) : VersionRange.Between(Min, Max)).Without(Except);
}
