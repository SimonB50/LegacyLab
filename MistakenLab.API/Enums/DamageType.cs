using System;

namespace MistakenLab.API.Enums;

public class DamageType : IEquatable<DamageType>
{
#if SERVER_IS_5 || SERVER_IS_6
    private DamageType(string value)
    {
        Value = value;
    }

    public string Value { get; private set; }
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
    private DamageType(DamageTypes.DamageType value)
    {
        Value = value;
    }

    public DamageTypes.DamageType Value { get; private set; }
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    private DamageType(PlayerStatsSystem.DeathTranslation value)
    {
        Value = value;
    }

    public PlayerStatsSystem.DeathTranslation Value { get; private set; }
#endif

    public static DamageType None { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("NONE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.None);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Unknown);
#endif

    public static DamageType Lure { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("LURE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Lure);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.UsedAs106Bait);
#endif

    public static DamageType Nuke { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("NUKE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Nuke);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Warhead);
#endif

    public static DamageType Wall { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("WALL");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Wall);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Crushed);
#endif

    public static DamageType Decontamination { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("DECONT");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Decont);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Decontamination);
#endif

    public static DamageType Tesla { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("TESLA");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Tesla);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Tesla);
#endif

    public static DamageType Falldown { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("FALLDOWN");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Falldown);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Falldown);
#endif

    public static DamageType Flying { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Flying detection");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Flying);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        DamageType.None;
#endif

    public static DamageType FriendlyFireDetector { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.FriendlyFireDetector);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.FriendlyFireDetector);
#endif

    public static DamageType Recontainment { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        DamageType.None;
#elif SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Recontainment);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Recontained);
#endif

    public static DamageType Bleeding { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.Bleeding);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Bleeding);
#endif

    public static DamageType Poison { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.Poison);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Poisoned);
#endif

    public static DamageType Asphyxiation { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.Asphyxiation);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Asphyxiated);
#endif

    public static DamageType Contain { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("CONTAIN");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Contain);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        DamageType.Recontainment;
#endif

    public static DamageType Pocket { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("POCKET");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Pocket);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.PocketDecay);
#endif

    public static DamageType RagdollLess { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("RAGDOLL-LESS");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.RagdollLess);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        DamageType.None;
#endif

    public static DamageType Com15 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Weapon:0");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Com15);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType P90 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Weapon:1");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.P90);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType E11StandardRifle { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Weapon:2");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.E11StandardRifle);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType Mp7 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Weapon:3");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Mp7);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType Logicer { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Weapon:4");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Logicer);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType Usp { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7
        DamageType.None;
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Usp);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType MicroHid { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        DamageType.None;
#elif SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.MicroHid);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.MicroHID);
#endif

    public static DamageType Grenade { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("GRENADE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Grenade);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Explosion);
#endif

    public static DamageType Scp049 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:049");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp049);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp049);
#endif

    public static DamageType Scp0492 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:0492");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp0492);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Zombie);
#endif

    public static DamageType Scp096 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:096");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp096);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp096);
#endif

    public static DamageType Scp106 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:106");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp106);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.PocketDecay);
#endif

    public static DamageType Scp173 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:173");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp173);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp173);
#endif

    public static DamageType Scp939 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:939");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp939);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp939);
#elif SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp939Other);
#endif

    public static DamageType Scp207 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        DamageType.None;
#elif SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp207);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp207);
#endif

    public static DamageType SeveredHands { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.SeveredHands);
#endif

    public static DamageType Hypothermia { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Hypothermia);
#endif

    public static DamageType Crushed { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Crushed);
#endif

    public static DamageType Shotgun { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType Disruptor { get; } =
        DamageType.None;

    public static DamageType BulletWounds { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType CardiacArrest { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        DamageType.Scp049;
#elif SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.CardiacArrest);
#endif

    public static DamageType Scp939Lunge { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        DamageType.Scp939;
#elif SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp939Lunge);
#endif

    public static DamageType Scp939Other { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        DamageType.Scp939;
#elif SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp939Other);
#endif

    public static DamageType Scp3114Slap { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12
        DamageType.None;
#elif SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp3114Slap);
#endif

    public static DamageType MarshmallowMan { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12
        DamageType.None;
#elif SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.MarshmallowMan);
#endif

#if SERVER_IS_5 || SERVER_IS_6
    internal static DamageType FromHitInfo(PlayerStats.HitInfo info)
    {
        return !string.IsNullOrEmpty(info.tool) ? new DamageType(info.tool) : None;
    }
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
    internal static DamageType FromHitInfo(PlayerStats.HitInfo info)
    {
        DamageTypes.DamageType dt = info.GetDamageType();
        return dt != null ? new DamageType(dt) : None;
    }
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public PlayerStatsSystem.DamageHandlerBase ToHandler(float amount, ReferenceHub attacker = null)
    {
        if (attacker != null)
            return new PlayerDamageHandler(attacker, amount, this.Value);

        return new PlayerStatsSystem.UniversalDamageHandler(amount, this.Value);
    }

    internal static DamageType FromHandler(PlayerStatsSystem.DamageHandlerBase handler)
    {
        if (handler == null)
            return None;

        if (handler is PlayerStatsSystem.UniversalDamageHandler universal &&
            PlayerStatsSystem.DeathTranslations.TranslationsById.TryGetValue(universal.TranslationId, out PlayerStatsSystem.DeathTranslation uDt))
        {
            return new DamageType(uDt);
        }

        if (handler is PlayerStatsSystem.ScpDamageHandler scp &&
            PlayerStatsSystem.DeathTranslations.TranslationsById.TryGetValue(scp._translationId, out PlayerStatsSystem.DeathTranslation sDt))
        {
            return new DamageType(sDt);
        }

        if (handler is PlayerStatsSystem.FirearmDamageHandler)
            return BulletWounds;
        if (handler is PlayerStatsSystem.ExplosionDamageHandler)
            return Grenade;
        if (handler is PlayerStatsSystem.MicroHidDamageHandler)
            return MicroHid;
        if (handler is PlayerStatsSystem.WarheadDamageHandler)
            return Nuke;
        if (handler is PlayerStatsSystem.RecontainmentDamageHandler)
            return Recontainment;
        if (handler is PlayerStatsSystem.Scp096DamageHandler)
            return Scp096;
#if SERVER_IS_12 || SERVER_IS_13
        if (handler is PlayerStatsSystem.Scp049DamageHandler)
            return Scp049;
        if (handler is PlayerRoles.PlayableScps.Scp939.Scp939DamageHandler)
            return Scp939;
#endif
#if SERVER_IS_13
        if (handler is PlayerRoles.PlayableScps.Scp3114.Scp3114DamageHandler)
            return Scp3114Slap;
#endif

        return None;
    }
#endif

    public bool Equals(DamageType other)
    {
        if (ReferenceEquals(other, null))
            return false;
        if (ReferenceEquals(this, other))
            return true;
#if SERVER_IS_5 || SERVER_IS_6
        return string.Equals(this.Value, other.Value, StringComparison.OrdinalIgnoreCase);
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        return this.Value == other.Value;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        return this.Value.Id == other.Value.Id;
#endif
    }

    public override bool Equals(object obj) => obj is DamageType other && Equals(other);

    public override int GetHashCode()
    {
#if SERVER_IS_5 || SERVER_IS_6
        return this.Value != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(this.Value) : 0;
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        return this.Value != null ? this.Value.GetHashCode() : 0;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        return this.Value.Id.GetHashCode();
#endif
    }

    public static bool operator ==(DamageType left, DamageType right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (ReferenceEquals(left, null) || ReferenceEquals(right, null))
            return false;
        return left.Equals(right);
    }

    public static bool operator !=(DamageType left, DamageType right) => !(left == right);

    public override string ToString()
    {
#if SERVER_IS_5 || SERVER_IS_6
        return this.Value;
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        return this.Value.name;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        return this.Value.LogLabel;
#endif
    }

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    private sealed class PlayerDamageHandler : PlayerStatsSystem.ScpDamageHandler
    {
        public PlayerDamageHandler(ReferenceHub attacker, float amount, PlayerStatsSystem.DeathTranslation translation)
            : base(attacker, amount, translation)
        {
        }

        public override void ProcessDamage(ReferenceHub ply)
        {
        }
    }
#endif
}
