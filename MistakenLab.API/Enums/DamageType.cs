namespace MistakenLab.API.Enums;

public class DamageType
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

    public static DamageType None =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("NONE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.None);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Unknown);
#endif

    public static DamageType Lure =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("LURE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Lure);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.UsedAs106Bait);
#endif

    public static DamageType Nuke =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("NUKE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Nuke);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Warhead);
#endif

    public static DamageType Wall =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("WALL");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Wall);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Crushed);
#endif

    public static DamageType Decontamination =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("DECONT");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Decont);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Decontamination);
#endif

    public static DamageType Tesla =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("TESLA");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Tesla);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Tesla);
#endif

    public static DamageType Falldown =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("FALLDOWN");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Falldown);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Falldown);
#endif

    public static DamageType Flying =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Flying detection");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Flying);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        DamageType.None;
#endif

    public static DamageType FriendlyFireDetector =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.FriendlyFireDetector);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.FriendlyFireDetector);
#endif

    public static DamageType Recontainment =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        DamageType.None;
#elif SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Recontainment);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Recontained);
#endif

    public static DamageType Bleeding =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.Bleeding);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Bleeding);
#endif

    public static DamageType Poison =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.Poison);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Poisoned);
#endif

    public static DamageType Asphyxiation =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.Asphyxiation);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Asphyxiated);
#endif

    public static DamageType Contain =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("CONTAIN");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Contain);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        DamageType.Recontainment;
#endif

    public static DamageType Pocket =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("POCKET");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Pocket);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.PocketDecay);
#endif

    public static DamageType RagdollLess =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("RAGDOLL-LESS");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.RagdollLess);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        DamageType.None;
#endif

    public static DamageType Com15 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Weapon:0");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Com15);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType P90 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Weapon:1");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.P90);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType E11StandardRifle =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Weapon:2");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.E11StandardRifle);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType Mp7 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Weapon:3");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Mp7);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType Logicer =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Weapon:4");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Logicer);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType Usp =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7
        DamageType.None;
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Usp);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType MicroHid =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        DamageType.None;
#elif SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.MicroHid);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.MicroHID);
#endif

    public static DamageType Grenade =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("GRENADE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Grenade);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Explosion);
#endif

    public static DamageType Scp049 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:049");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp049);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp049);
#endif

    public static DamageType Scp0492 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:0492");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp0492);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Zombie);
#endif

    public static DamageType Scp096 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:096");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp096);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp096);
#endif

    public static DamageType Scp106 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:106");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp106);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.PocketDecay);
#endif

    public static DamageType Scp173 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:173");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp173);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp173);
#endif

    public static DamageType Scp939 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:939");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp939);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp939);
#elif SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp939Other);
#endif

    public static DamageType Scp207 =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        DamageType.None;
#elif SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp207);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp207);
#endif

    public static DamageType SeveredHands =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.SeveredHands);
#endif

    public static DamageType Hypothermia =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Hypothermia);
#endif

    public static DamageType Crushed =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Crushed);
#endif

    public static DamageType Shotgun =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType Disruptor =>
        DamageType.None;

    public static DamageType BulletWounds =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType CardiacArrest =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        DamageType.Scp049;
#elif SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.CardiacArrest);
#endif

    public static DamageType Scp939Lunge =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        DamageType.Scp939;
#elif SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp939Lunge);
#endif

    public static DamageType Scp939Other =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        DamageType.Scp939;
#elif SERVER_IS_12 || SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp939Other);
#endif

    public static DamageType Scp3114Slap =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12
        DamageType.None;
#elif SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp3114Slap);
#endif

    public static DamageType MarshmallowMan =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12
        DamageType.None;
#elif SERVER_IS_13
        new DamageType(PlayerStatsSystem.DeathTranslations.MarshmallowMan);
#endif

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public PlayerStatsSystem.DamageHandlerBase ToHandler(float amount, ReferenceHub attacker = null)
    {
        if (attacker != null)
            return new PlayerDamageHandler(attacker, amount, this.Value);

        return new PlayerStatsSystem.UniversalDamageHandler(amount, this.Value);
    }
#endif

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
