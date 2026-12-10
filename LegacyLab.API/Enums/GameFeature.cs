using LegacyLab.API.Features;

namespace LegacyLab.API.Enums;

/// <summary>
/// LegacyLab features that only some game versions have. Check one with
/// <see cref="VersionSupport.IsSupported(GameFeature)"/>; its versions are in its <see cref="SupportedVersionsAttribute"/>.
/// </summary>
/// <remarks>
/// Version-limited events are not listed here: they carry <see cref="SupportedVersionsAttribute"/> themselves (see
/// <see cref="VersionSupport.IsSupported(System.Reflection.MemberInfo)"/>).
/// </remarks>
public enum GameFeature
{
    /// <summary>
    /// Remote Admin groups (<c>UserGroup</c>): <c>RemoteAdminGroups</c>,
    /// <c>Player.Group</c>.
    /// </summary>
    [SupportedVersions(6)]
    RemoteAdminGroups,

    /// <summary>
    /// Reserved slots: <c>ReservedSlots</c>.
    /// </summary>
    [SupportedVersions(7)]
    ReservedSlots,

    /// <summary>
    /// Changing the reserved slot capacity at runtime: <c>ReservedSlots.Capacity</c>.
    /// </summary>
    [SupportedVersions(9, Note = "v7-v8 use the reserved_slots config")]
    ReservedSlotCapacity,

    /// <summary>
    /// Generators: <c>Generator</c>.
    /// </summary>
    [SupportedVersions(8)]
    Generators,

    /// <summary>
    /// Light blackouts: <c>Map.Blackout</c> (v8: Heavy Containment only).
    /// </summary>
    [SupportedVersions(8)]
    Blackout,

    /// <summary>
    /// A blackout of the whole facility: <c>Map.Blackout</c> with <see cref="ZoneType.Unknown"/>.
    /// </summary>
    [SupportedVersions(9)]
    FacilityBlackout,

    /// <summary>
    /// A blackout of one zone other than Heavy Containment: <c>Map.Blackout</c>.
    /// </summary>
    [SupportedVersions(10)]
    ZoneBlackout,

    /// <summary>
    /// Turning the lights of single rooms or zones on and off, and room blackouts:
    /// <c>Room.LightsEnabled</c>, <c>Room.Blackout</c>,
    /// <c>Map.SetLightsEnabled</c>.
    /// </summary>
    [SupportedVersions(10)]
    RoomLights,

    /// <summary>
    /// Light intensity: <c>Room.LightIntensity</c>,
    /// <c>Map.SetLightIntensity</c>.
    /// </summary>
    [SupportedVersions(10, 12)]
    LightIntensity,

    /// <summary>
    /// Light color: <c>Room.SetLightColor</c>,
    /// <c>Map.SetLightColor</c>.
    /// </summary>
    [SupportedVersions(11)]
    LightColor,

    /// <summary>
    /// Artificial health (AHP): <c>Player.ArtificialHealth</c>.
    /// </summary>
    [SupportedVersions(9)]
    ArtificialHealth,

    /// <summary>
    /// Status effects: <c>Player.GetEffect</c>, <c>StatusEffect</c>.
    /// </summary>
    [SupportedVersions(9)]
    StatusEffects,

    /// <summary>
    /// Status effect durations: <c>StatusEffect.Duration</c>.
    /// </summary>
    [SupportedVersions(10)]
    EffectDurations,

    /// <summary>
    /// Stamina: <c>Player.Stamina</c>.
    /// </summary>
    [SupportedVersions(10)]
    Stamina,

    /// <summary>
    /// Respawn tickets: <c>Respawn.GetTickets</c> and related methods.
    /// </summary>
    [SupportedVersions(10, Except = new[] { 12, 13 }, Note = "v12-v13 use tokens; on v14+ these are the main waves' respawn tokens")]
    RespawnTickets,

    /// <summary>
    /// Respawn tokens: <c>Respawn.GetTokens</c> and related methods.
    /// </summary>
    [SupportedVersions(12, 13, Note = "v10-v11 and v14+ use tickets")]
    RespawnTokens,

    /// <summary>
    /// Respawn dominance: <c>Respawn.GetDominance</c> and related methods.
    /// </summary>
    [SupportedVersions(12, 13)]
    RespawnDominance,

    /// <summary>
    /// Dummy players: <c>Dummy</c>.
    /// </summary>
    [SupportedVersions(13, Note = "other versions are planned")]
    Dummies,

    /// <summary>
    /// Knowing whom a spectator watches: <c>Player.SpectatedPlayer</c> (always <see langword="null"/> before v11).
    /// </summary>
    [SupportedVersions(11)]
    SpectatedPlayer,
}
