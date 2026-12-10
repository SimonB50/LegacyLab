namespace LegacyLab.API.Enums;

/// <summary>
/// Player status effects. Effects exist from v9; each version has its own set, so an effect missing on the running
/// version is simply not found (see <c>Player.GetEffect</c>). Version ranges are given per member.
/// </summary>
public enum EffectType
{
    /// <summary>No effect.</summary>
    None = 0,

    /// <summary>SCP-207 speed boost (v9+).</summary>
    Scp207,

    /// <summary>Invisibility (v9-v10: the SCP-268 effect, v11+: Invisible).</summary>
    Invisible,

    /// <summary>Pocket dimension corrosion (v9+).</summary>
    Corroding,

    /// <summary>SCP-106 sinkhole slow (v9+).</summary>
    Sinkhole,

    /// <summary>SCP-939 vision effect (v10-v11).</summary>
    Visuals939,

    /// <summary>Light containment decontamination damage (v10+).</summary>
    Decontaminating,

    /// <summary>Flashbang blindness (v10+).</summary>
    Flashed,

    /// <summary>SCP-939 amnesia (v10-v11: Amnesia, v12+: AmnesiaVision).</summary>
    AmnesiaVision,

    /// <summary>SCP-939 amnesia that blocks items (v12+).</summary>
    AmnesiaItems,

    /// <summary>Blurred vision (v10-v13: Blinded, v14+: Blurred).</summary>
    Blinded,

    /// <summary>Hemorrhage (v10+).</summary>
    Hemorrhage,

    /// <summary>Poison (v10+).</summary>
    Poisoned,

    /// <summary>Bleeding (v10+).</summary>
    Bleeding,

    /// <summary>Slowed movement (v10+).</summary>
    Disabled,

    /// <summary>Cannot move (v10+).</summary>
    Ensnared,

    /// <summary>Concussion (v10+).</summary>
    Concussed,

    /// <summary>Burns, more damage taken (v10+).</summary>
    Burned,

    /// <summary>Muffled hearing (v10+).</summary>
    Deafened,

    /// <summary>Stamina drains (v10+).</summary>
    Asphyxiated,

    /// <summary>No stamina regeneration (v10+).</summary>
    Exhausted,

    /// <summary>Panic (v10 only).</summary>
    Panic,

    /// <summary>Unlimited stamina (v10+).</summary>
    Invigorated,

    /// <summary>Less damage from body shots (v11+).</summary>
    BodyshotReduction,

    /// <summary>Less damage taken (v11+).</summary>
    DamageReduction,

    /// <summary>Faster movement, intensity = percent (v11+).</summary>
    MovementBoost,

    /// <summary>Candy effect (v11+).</summary>
    RainbowTaste,

    /// <summary>SCP-1853 (v11+).</summary>
    Scp1853,

    /// <summary>Severed hands (v11+).</summary>
    SeveredHands,

    /// <summary>Stained by SCP-173's tantrum (v11+).</summary>
    Stained,

    /// <summary>Vitality (v11+).</summary>
    Vitality,

    /// <summary>Cardiac arrest from SCP-049 (v12+).</summary>
    CardiacArrest,

    /// <summary>Darkness vision (v12+).</summary>
    InsufficientLighting,

    /// <summary>Mutes the soundtrack (v12+).</summary>
    SoundtrackMute,

    /// <summary>Spawn protection (v12+).</summary>
    SpawnProtected,

    /// <summary>Traumatized by SCP-106 (v12+).</summary>
    Traumatized,

    /// <summary>Anti-SCP-207 (v13+).</summary>
    AntiScp207,

    /// <summary>Walks through doors (v13+).</summary>
    Ghostly,

    /// <summary>Pocket dimension corrosion (v13+).</summary>
    PocketCorroding,

    /// <summary>Scanned (v13+).</summary>
    Scanned,

    /// <summary>Silent footsteps (v13+).</summary>
    SilentWalk,

    /// <summary>Slower movement, intensity = percent (v13+).</summary>
    Slowness,

    /// <summary>Strangled by SCP-3114 (v13+).</summary>
    Strangled,

    /// <summary>Fog distance control (v13+).</summary>
    FogControl,

    /// <summary>AnomalousRegeneration (v14+).</summary>
    AnomalousRegeneration,

    /// <summary>AnomalousTarget (v14+).</summary>
    AnomalousTarget,

    /// <summary>BecomingFlamingo (v14+).</summary>
    BecomingFlamingo,

    /// <summary>Blindness, healable with SCP-500 (v14+). Not the old Blinded effect, see <see cref="Blinded"/>.</summary>
    Blindness,

    /// <summary>Fade (v14+).</summary>
    Fade,

    /// <summary>FocusedVision (v14+).</summary>
    FocusedVision,

    /// <summary>HeavyFooted (v14+).</summary>
    HeavyFooted,

    /// <summary>Lightweight (v14+).</summary>
    Lightweight,

    /// <summary>Metal (v14+).</summary>
    Metal,

    /// <summary>NightVision (v14+).</summary>
    NightVision,

    /// <summary>OrangeCandy (v14+).</summary>
    OrangeCandy,

    /// <summary>OrangeWitness (v14+).</summary>
    OrangeWitness,

    /// <summary>PitDeath (v14+).</summary>
    PitDeath,

    /// <summary>Prismatic (v14+).</summary>
    Prismatic,

    /// <summary>Scp1344 (v14+).</summary>
    Scp1344,

    /// <summary>Scp1344Detected (v14+).</summary>
    Scp1344Detected,

    /// <summary>Scp1509Resurrected (v14+).</summary>
    Scp1509Resurrected,

    /// <summary>Scp1576 (v14+).</summary>
    Scp1576,

    /// <summary>SeveredEyes (v14+).</summary>
    SeveredEyes,

    /// <summary>SlowMetabolism (v14+).</summary>
    SlowMetabolism,

    /// <summary>Spicy (v14+).</summary>
    Spicy,

    /// <summary>SugarCrave (v14+).</summary>
    SugarCrave,

    /// <summary>SugarHigh (v14+).</summary>
    SugarHigh,

    /// <summary>SugarRush (v14+).</summary>
    SugarRush,

    /// <summary>TemporaryBypass (v14+).</summary>
    TemporaryBypass,

    /// <summary>TraumatizedByEvil (v14+).</summary>
    TraumatizedByEvil,

    /// <summary>WhiteCandy (v14+).</summary>
    WhiteCandy,
}
