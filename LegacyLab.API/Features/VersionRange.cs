using System;
using System.Collections.Generic;
using System.Text;

namespace LegacyLab.API.Features;

/// <summary>
/// A set of SCP: Secret Laboratory major versions, usually one contiguous range such as <c>v9+</c> or <c>v10-v12</c>.
/// </summary>
/// <remarks>
/// <see cref="ToString"/> is the single format LegacyLab uses for versions in logs and docs: <c>all</c>, <c>v9+</c>,
/// <c>v10-v12</c>, <c>v13</c>, or several parts joined with a comma (<c>v5, v7+</c>). An open range (<c>v9+</c>)
/// includes every newer version, including ones released after this build.
/// </remarks>
public readonly struct VersionRange : IEquatable<VersionRange>
{
    private const int Highest = 30;

    private readonly uint _mask;
    private readonly bool _open;

    private VersionRange(uint mask, bool open)
    {
        _mask = mask;
        _open = open;
    }

    /// <summary>
    /// Gets a range containing every version.
    /// </summary>
    public static VersionRange All => From(0);

    /// <summary>
    /// Gets a range containing no version.
    /// </summary>
    public static VersionRange None => default;

    /// <summary>
    /// Gets the oldest version in the range, or -1 when it is empty.
    /// </summary>
    public int Min
    {
        get
        {
            for (int v = 0; v <= Highest; v++)
            {
                if (Contains(v))
                    return v;
            }

            return -1;
        }
    }

    /// <summary>
    /// Gets the newest version in the range: <see cref="int.MaxValue"/> for an open range (<c>v9+</c>), -1 when it is
    /// empty.
    /// </summary>
    public int Max
    {
        get
        {
            if (_open)
                return int.MaxValue;

            for (int v = Highest; v >= 0; v--)
            {
                if (Contains(v))
                    return v;
            }

            return -1;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the range contains no version.
    /// </summary>
    public bool IsEmpty => _mask == 0 && !_open;

    /// <summary>
    /// Gets a value indicating whether the range contains the running game version (<see cref="GameVersion.Major"/>).
    /// </summary>
    public bool IsCurrent => Contains(GameVersion.Major);

    /// <summary>
    /// Compares two ranges.
    /// </summary>
    /// <param name="left">The first range.</param>
    /// <param name="right">The second range.</param>
    /// <returns>Whether both contain the same versions.</returns>
    public static bool operator ==(VersionRange left, VersionRange right) => left.Equals(right);

    /// <summary>
    /// Compares two ranges.
    /// </summary>
    /// <param name="left">The first range.</param>
    /// <param name="right">The second range.</param>
    /// <returns>Whether the ranges contain different versions.</returns>
    public static bool operator !=(VersionRange left, VersionRange right) => !left.Equals(right);

    /// <summary>
    /// Creates a range of <paramref name="min"/> and every newer version (<c>v9+</c>).
    /// </summary>
    /// <param name="min">The oldest version.</param>
    /// <returns>The range.</returns>
    public static VersionRange From(int min) => new(MaskBetween(min, Highest), true);

    /// <summary>
    /// Creates a range of every version up to <paramref name="max"/> (inclusive).
    /// </summary>
    /// <param name="max">The newest version.</param>
    /// <returns>The range.</returns>
    public static VersionRange Until(int max) => new(MaskBetween(0, max), false);

    /// <summary>
    /// Creates a range from <paramref name="min"/> to <paramref name="max"/> (both inclusive).
    /// </summary>
    /// <param name="min">The oldest version.</param>
    /// <param name="max">The newest version.</param>
    /// <returns>The range.</returns>
    public static VersionRange Between(int min, int max) => new(MaskBetween(min, max), false);

    /// <summary>
    /// Creates a range of exactly one version.
    /// </summary>
    /// <param name="version">The version.</param>
    /// <returns>The range.</returns>
    public static VersionRange Only(int version) => Between(version, version);

    /// <summary>
    /// Gets whether the range contains a major version.
    /// </summary>
    /// <param name="major">The major version.</param>
    /// <returns><see langword="true"/> when the version is in the range.</returns>
    public bool Contains(int major)
    {
        if (major < 0)
            return false;

        return major > Highest ? _open : (_mask & (1u << major)) != 0;
    }

    /// <summary>
    /// Creates a copy of this range without some versions.
    /// </summary>
    /// <param name="versions">The versions to remove.</param>
    /// <returns>The new range.</returns>
    public VersionRange Without(params int[] versions)
    {
        uint mask = _mask;
        if (versions != null)
        {
            foreach (int v in versions)
            {
                if (v >= 0 && v <= Highest)
                    mask &= ~(1u << v);
            }
        }

        return new VersionRange(mask, _open);
    }

    /// <summary>
    /// Creates a range with the versions of this range and of <paramref name="other"/>.
    /// </summary>
    /// <param name="other">The other range.</param>
    /// <returns>The combined range.</returns>
    public VersionRange Or(VersionRange other) => new(_mask | other._mask, _open || other._open);

    /// <inheritdoc/>
    public bool Equals(VersionRange other) => _mask == other._mask && _open == other._open;

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is VersionRange other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => (int)_mask ^ (_open ? int.MinValue : 0);

    /// <summary>
    /// Formats the range for logs and docs, e.g. <c>all</c>, <c>v9+</c>, <c>v10-v12</c>, <c>v5, v7+</c>.
    /// </summary>
    /// <returns>The formatted range; <c>none</c> when it is empty.</returns>
    public override string ToString()
    {
        int oldest = GameVersion.Oldest;
        List<string> parts = new();
        int v = oldest;
        while (v <= Highest)
        {
            if (!Contains(v))
            {
                v++;
                continue;
            }

            int start = v;
            while (v + 1 <= Highest && Contains(v + 1))
                v++;

            if (v == Highest && _open)
                parts.Add(start == oldest ? "all" : $"v{start}+");
            else if (start == v)
                parts.Add($"v{start}");
            else
                parts.Add($"v{start}-v{v}");

            v++;
        }

        if (parts.Count == 0)
            return "none";

        StringBuilder builder = new();
        for (int i = 0; i < parts.Count; i++)
        {
            if (i > 0)
                builder.Append(", ");

            builder.Append(parts[i]);
        }

        return builder.ToString();
    }

    private static uint MaskBetween(int min, int max)
    {
        if (min < 0)
            min = 0;

        if (max > Highest)
            max = Highest;

        uint mask = 0;
        for (int v = min; v <= max; v++)
            mask |= 1u << v;

        return mask;
    }
}
