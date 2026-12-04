using System;
using System.Collections.Generic;
using System.Reflection;

using LegacyLab.API.Enums;

namespace LegacyLab.API.Features;

/// <summary>
/// One place to ask what the running game version supports: <see cref="GameFeature"/>s, version-limited events and any
/// member marked with <see cref="SupportedVersionsAttribute"/>.
/// </summary>
/// <remarks>
/// <para>
/// LegacyLab compiles every API on every version. Where the game lacks something, setters and actions do nothing,
/// return <see langword="false"/> or <see langword="null"/>, and log one warning per feature through
/// <see cref="Report(GameFeature, string)"/>; getters quietly return a default (0, <see langword="null"/>, empty).
/// Check <see cref="IsSupported(GameFeature)"/> first to choose another path instead.
/// </para>
/// <para>
/// Version-limited events carry <see cref="SupportedVersionsAttribute"/>; when an <see cref="Events.EventModule"/>
/// handles one that the running version never raises, <see cref="Events.EventManager"/> logs it once (turn that off
/// per module with <see cref="Events.EventModule.WarnUnsupportedEvents"/>, or for everyone with <see cref="EventWarningsEnabled"/>).
/// </para>
/// </remarks>
public static class VersionSupport
{
    private static readonly VersionRange[] FeatureRanges;
    private static readonly string[] FeatureNotes;
    private static readonly Dictionary<MemberInfo, SupportedVersionsAttribute> MemberAttributes = new();
    private static readonly HashSet<string> Reported = new();

    static VersionSupport()
    {
        Array values = Enum.GetValues(typeof(GameFeature));
        int count = 0;
        foreach (GameFeature feature in values)
            count = Math.Max(count, (int)feature + 1);

        FeatureRanges = new VersionRange[count];
        FeatureNotes = new string[count];
        for (int i = 0; i < count; i++)
            FeatureRanges[i] = VersionRange.All;

        foreach (FieldInfo field in typeof(GameFeature).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            int index = (int)field.GetValue(null);
            SupportedVersionsAttribute attribute = GetAttribute(field);
            if (attribute == null)
                continue;

            FeatureRanges[index] = attribute.Range;
            FeatureNotes[index] = attribute.Note;
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether using an unsupported feature logs a warning (once per feature).
    /// </summary>
    public static bool WarningsEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="Events.EventManager"/> logs (once per event and plugin) that a
    /// handler was bound to an event the running version never raises. This switch applies to every plugin; a single
    /// module can opt out with <see cref="Events.EventModule.WarnUnsupportedEvents"/>.
    /// </summary>
    public static bool EventWarningsEnabled { get; set; } = true;

    /// <summary>
    /// Gets whether the running game version supports a feature.
    /// </summary>
    /// <param name="feature">The feature.</param>
    /// <returns><see langword="true"/> when it is supported.</returns>
    public static bool IsSupported(GameFeature feature) => GetRange(feature).IsCurrent;

    /// <summary>
    /// Gets the game versions that support a feature.
    /// </summary>
    /// <param name="feature">The feature.</param>
    /// <returns>The versions; <see cref="VersionRange.All"/> for an unknown value.</returns>
    public static VersionRange GetRange(GameFeature feature)
    {
        int index = (int)feature;
        return index >= 0 && index < FeatureRanges.Length ? FeatureRanges[index] : VersionRange.All;
    }

    /// <summary>
    /// Gets whether the running game version supports a member, event or type. Members without
    /// <see cref="SupportedVersionsAttribute"/> inherit it from their declaring type, otherwise they are supported.
    /// </summary>
    /// <param name="member">The member, e.g. <c>typeof(PlayerEvents).GetEvent(nameof(PlayerEvents.PlayerFlashed))</c>.</param>
    /// <returns><see langword="true"/> when it is supported.</returns>
    public static bool IsSupported(MemberInfo member) => GetRange(member).IsCurrent;

    /// <summary>
    /// Gets the game versions that support a member, event or type (see <see cref="IsSupported(MemberInfo)"/>).
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The versions; <see cref="VersionRange.All"/> when nothing limits it.</returns>
    public static VersionRange GetRange(MemberInfo member)
    {
        SupportedVersionsAttribute attribute = FindAttribute(member);
        return attribute?.Range ?? VersionRange.All;
    }

    /// <summary>
    /// Gets every feature the running game version supports.
    /// </summary>
    /// <returns>The features.</returns>
    public static List<GameFeature> GetSupportedFeatures() => GetFeatures(true);

    /// <summary>
    /// Gets every feature the running game version does not support.
    /// </summary>
    /// <returns>The features.</returns>
    public static List<GameFeature> GetUnsupportedFeatures() => GetFeatures(false);

    /// <summary>
    /// Returns whether a feature is supported, logging a warning (once) when it is not. Use it to guard code that needs
    /// the feature: <c>if (!VersionSupport.Require(GameFeature.Stamina)) return;</c>.
    /// </summary>
    /// <param name="feature">The feature.</param>
    /// <param name="what">What was attempted, e.g. <c>Player.Stamina</c>; defaults to the feature name.</param>
    /// <returns><see langword="true"/> when it is supported.</returns>
    public static bool Require(GameFeature feature, string what = null) => IsSupported(feature) || Report(feature, what);

    /// <summary>
    /// Logs (once per <paramref name="what"/>) that the running game version cannot do something that needs a feature.
    /// </summary>
    /// <param name="feature">The feature.</param>
    /// <param name="what">What was attempted, e.g. <c>Player.Stamina</c>; defaults to the feature name.</param>
    /// <returns>Always <see langword="false"/>, so callers can <c>return VersionSupport.Report(...)</c>.</returns>
    public static bool Report(GameFeature feature, string what = null)
    {
        int index = (int)feature;
        string note = index >= 0 && index < FeatureNotes.Length ? FeatureNotes[index] : null;
        return Report(what ?? feature.ToString(), GetRange(feature), note);
    }

    /// <summary>
    /// Logs (once per <paramref name="what"/>) that the running game version cannot do something. Plugins can use it
    /// for their own version-limited features so all such warnings look the same.
    /// </summary>
    /// <param name="what">What was attempted, e.g. <c>MyPlugin.Fly</c>.</param>
    /// <param name="supported">The versions that support it.</param>
    /// <param name="note">An optional hint, e.g. <c>v12+ use tokens</c>.</param>
    /// <returns>Always <see langword="false"/>.</returns>
    public static bool Report(string what, VersionRange supported, string note = null)
    {
        if (!WarningsEnabled || what == null)
            return false;

        bool first;
        lock (Reported)
            first = Reported.Add(what);

        if (first)
        {
            string hint = string.IsNullOrEmpty(note) ? string.Empty : "; " + note;
            ConsoleLogger.Warn($"{what} is not supported on this game version (v{GameVersion.Major}; needs {supported}{hint}).");
        }

        return false;
    }

    /// <summary>
    /// Logs once per event that a handler was bound to an event the running version never raises.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="handler">The handler method.</param>
    /// <param name="target">The handler instance.</param>
    internal static void ReportEvent(EventInfo @event, MethodInfo handler, object target)
    {
        if (!EventWarningsEnabled || (target is Events.EventModule module && !module.WarnUnsupportedEvents))
            return;

        // Once per event and plugin assembly, so one plugin's warning does not hide another's.
        string name = @event.DeclaringType?.Name + "." + @event.Name;
        bool first;
        lock (Reported)
            first = Reported.Add("event:" + handler.DeclaringType?.Assembly.FullName + ":" + name);

        if (first)
        {
            ConsoleLogger.Warn(
                $"{handler.DeclaringType?.FullName}.{handler.Name} handles {name}, which is never raised on this game version " +
                $"(v{GameVersion.Major}; raised on {GetRange(@event)}).");
        }
    }

    private static List<GameFeature> GetFeatures(bool supported)
    {
        List<GameFeature> list = new();
        foreach (GameFeature feature in Enum.GetValues(typeof(GameFeature)))
        {
            if (IsSupported(feature) == supported)
                list.Add(feature);
        }

        return list;
    }

    private static SupportedVersionsAttribute FindAttribute(MemberInfo member)
    {
        if (member == null)
            return null;

        lock (MemberAttributes)
        {
            if (MemberAttributes.TryGetValue(member, out SupportedVersionsAttribute cached))
                return cached;
        }

        SupportedVersionsAttribute attribute = GetAttribute(member);
        if (attribute == null && member.DeclaringType != null)
            attribute = FindAttribute(member.DeclaringType);

        lock (MemberAttributes)
            MemberAttributes[member] = attribute;

        return attribute;
    }

    private static SupportedVersionsAttribute GetAttribute(MemberInfo member)
    {
        object[] attributes = member.GetCustomAttributes(typeof(SupportedVersionsAttribute), false);
        return attributes.Length > 0 ? (SupportedVersionsAttribute)attributes[0] : null;
    }
}
