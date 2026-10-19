namespace MistakenLab.API.Enums;

public class DamageType
{
#if SERVER_IS_5 || SERVER_IS_6
    private DamageType(string value) { this.Value = value; }

    public string Value { get; private set; }
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
    private DamageType(DamageTypes.DamageType value) { this.Value = value; }

    public DamageTypes.DamageType Value { get; private set; }
#elif SERVER_IS_11
    private DamageType(PlayerStatsSystem.DeathTranslation value) { this.Value = value; }

    public PlayerStatsSystem.DeathTranslation Value { get; private set; }
#endif

    public static DamageType None =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("NONE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.None);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Unknown);
#endif

    public static DamageType Lure =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("LURE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Lure);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.UsedAs106Bait);
#endif

    public static DamageType Nuke =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("NUKE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Nuke);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Warhead);
#endif

    public static DamageType Wall =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("WALL");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Wall);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Crushed);
#endif

    public static DamageType Decont =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("DECONT");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Decont);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Decontamination);
#endif

    public static DamageType Tesla =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("TESLA");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Tesla);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Tesla);
#endif

    public static DamageType Falldown =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("FALLDOWN");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Falldown);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Falldown);
#endif

    public static DamageType Flying =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Flying detection");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Flying);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Unknown);
#endif

    public static DamageType FriendlyFireDetector =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.FriendlyFireDetector);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.FriendlyFireDetector);
#endif

    public static DamageType Recontainment =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        DamageType.None;
#elif SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Recontainment);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Recontained);
#endif

    public static DamageType Bleeding =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.Bleeding);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Bleeding);
#endif

    public static DamageType Poison =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.Poison);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Poisoned);
#endif

    public static DamageType Asphyxiation =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.Asphyxiation);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Asphyxiated);
#endif

    public static DamageType Contain =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("CONTAIN");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Contain);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Recontained);
#endif

    public static DamageType Pocket =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("POCKET");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Pocket);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.PocketDecay);
#endif

    public static DamageType RagdollLess =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("RAGDOLL-LESS");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.RagdollLess);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Unknown);
#endif

    public static DamageType Com15 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Weapon:0");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Com15);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType P90 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Weapon:1");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.P90);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType E11StandardRifle =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Weapon:2");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.E11StandardRifle);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType Mp7 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Weapon:3");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Mp7);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType Logicer =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("Weapon:4");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Logicer);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType Usp =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7
        DamageType.None;
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Usp);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType MicroHid =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        DamageType.None;
#elif SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.MicroHid);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.MicroHID);
#endif

    public static DamageType Grenade =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("GRENADE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Grenade);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Explosion);
#endif

    public static DamageType Scp049 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:049");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp049);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp049);
#endif

    public static DamageType Scp0492 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:0492");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp0492);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Zombie);
#endif

    public static DamageType Scp096 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:096");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp096);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp096);
#endif

    public static DamageType Scp106 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:106");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp106);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.PocketDecay);
#endif

    public static DamageType Scp173 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:173");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp173);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp173);
#endif

    public static DamageType Scp939 =>
#if SERVER_IS_5 || SERVER_IS_6
        new DamageType("SCP:939");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp939);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp939);
#endif

    public static DamageType Scp207 =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        DamageType.None;
#elif SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp207);
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Scp207);
#endif

    public static DamageType SeveredHands =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.SeveredHands);
#endif

    public static DamageType Hypothermia =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Hypothermia);
#endif

    public static DamageType Crushed =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Crushed);
#endif

    public static DamageType Shotgun =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.BulletWounds);
#endif

    public static DamageType Disruptor =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Unknown);
#endif

    public static DamageType Scp018 =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        DamageType.None;
#elif SERVER_IS_11
        new DamageType(PlayerStatsSystem.DeathTranslations.Unknown);
#endif

#if SERVER_IS_11
    public bool IsEnvironmental =>
        this == Falldown ||
        this == Tesla ||
        this == Decont ||
        this == Wall ||
        this == Crushed ||
        this == Pocket ||
        this == Bleeding ||
        this == Poison ||
        this == Asphyxiation ||
        this == Scp207 ||
        this == SeveredHands ||
        this == Hypothermia ||
        this == FriendlyFireDetector ||
        this == Flying ||
        this == RagdollLess ||
        this == None;

    public PlayerStatsSystem.DamageHandlerBase ToHandler(float amount = -1f, Features.Wrappers.Player attacker = null)
    {
        if (this == Nuke)
        {
            return new PlayerStatsSystem.WarheadDamageHandler();
        }

        ReferenceHub attackerHub = attacker != null ? ReferenceHub.GetHub(attacker.GameObject) : null;

        if (this == Recontainment || this == Contain)
        {
            if (attackerHub != null)
            {
                return new PlayerStatsSystem.RecontainmentDamageHandler(new Footprinting.Footprint(attackerHub));
            }

            return new PlayerStatsSystem.UniversalDamageHandler(amount, PlayerStatsSystem.DeathTranslations.Recontained);
        }

        if (IsEnvironmental || attackerHub == null)
        {
            return new PlayerStatsSystem.UniversalDamageHandler(amount, this.Value);
        }

        return new PlayerStatsSystem.ScpDamageHandler(attackerHub, amount, this.Value);
    }

    public static DamageType FromHandler(PlayerStatsSystem.DamageHandlerBase handler)
    {
        if (handler == null)
        {
            return None;
        }

        if (handler is PlayerStatsSystem.WarheadDamageHandler)
        {
            return Nuke;
        }

        if (handler is PlayerStatsSystem.RecontainmentDamageHandler)
        {
            return Recontainment;
        }

        if (handler is PlayerStatsSystem.MicroHidDamageHandler)
        {
            return MicroHid;
        }

        if (handler is PlayerStatsSystem.ExplosionDamageHandler)
        {
            return Grenade;
        }

        if (handler is PlayerStatsSystem.Scp096DamageHandler)
        {
            return Scp096;
        }

        if (handler is PlayerStatsSystem.Scp018DamageHandler)
        {
            return Scp018;
        }

        if (handler is PlayerStatsSystem.DisruptorDamageHandler)
        {
            return Disruptor;
        }

        if (handler is PlayerStatsSystem.FirearmDamageHandler firearm)
        {
            switch (firearm.WeaponType)
            {
                case ItemType.GunCOM15:
                case ItemType.GunCOM18:
                    return Com15;
                case ItemType.GunE11SR:
                    return E11StandardRifle;
                case ItemType.GunLogicer:
                case ItemType.GunAK:
                    return Logicer;
                case ItemType.GunRevolver:
                    return Usp;
                case ItemType.GunCrossvec:
                case ItemType.GunFSP9:
                    return P90;
                case ItemType.GunShotgun:
                    return Shotgun;
                case ItemType.ParticleDisruptor:
                    return Disruptor;
                default:
                    return E11StandardRifle;
            }
        }

        if (handler is PlayerStatsSystem.UniversalDamageHandler universal)
        {
            if (PlayerStatsSystem.DeathTranslations.TranslationsById.TryGetValue(universal.TranslationId, out var translation))
            {
                return FromTranslation(translation);
            }
        }

        if (handler is PlayerStatsSystem.ScpDamageHandler scp)
        {
            if (PlayerStatsSystem.DeathTranslations.TranslationsById.TryGetValue(scp._translationId, out var translation))
            {
                return FromTranslation(translation);
            }
        }

        return None;
    }

    public static DamageType FromTranslation(PlayerStatsSystem.DeathTranslation translation)
    {
        byte id = translation.Id;
        if (id == PlayerStatsSystem.DeathTranslations.Recontained.Id) return Recontainment;
        if (id == PlayerStatsSystem.DeathTranslations.Warhead.Id) return Nuke;
        if (id == PlayerStatsSystem.DeathTranslations.Scp049.Id) return Scp049;
        if (id == PlayerStatsSystem.DeathTranslations.Asphyxiated.Id) return Asphyxiation;
        if (id == PlayerStatsSystem.DeathTranslations.Bleeding.Id) return Bleeding;
        if (id == PlayerStatsSystem.DeathTranslations.Falldown.Id) return Falldown;
        if (id == PlayerStatsSystem.DeathTranslations.PocketDecay.Id) return Pocket;
        if (id == PlayerStatsSystem.DeathTranslations.Decontamination.Id) return Decont;
        if (id == PlayerStatsSystem.DeathTranslations.Poisoned.Id) return Poison;
        if (id == PlayerStatsSystem.DeathTranslations.Scp207.Id) return Scp207;
        if (id == PlayerStatsSystem.DeathTranslations.SeveredHands.Id) return SeveredHands;
        if (id == PlayerStatsSystem.DeathTranslations.MicroHID.Id) return MicroHid;
        if (id == PlayerStatsSystem.DeathTranslations.Tesla.Id) return Tesla;
        if (id == PlayerStatsSystem.DeathTranslations.Explosion.Id) return Grenade;
        if (id == PlayerStatsSystem.DeathTranslations.Scp096.Id) return Scp096;
        if (id == PlayerStatsSystem.DeathTranslations.Scp173.Id) return Scp173;
        if (id == PlayerStatsSystem.DeathTranslations.Scp939.Id) return Scp939;
        if (id == PlayerStatsSystem.DeathTranslations.Zombie.Id) return Scp0492;
        if (id == PlayerStatsSystem.DeathTranslations.BulletWounds.Id) return E11StandardRifle;
        if (id == PlayerStatsSystem.DeathTranslations.Crushed.Id) return Wall;
        if (id == PlayerStatsSystem.DeathTranslations.UsedAs106Bait.Id) return Lure;
        if (id == PlayerStatsSystem.DeathTranslations.FriendlyFireDetector.Id) return FriendlyFireDetector;
        if (id == PlayerStatsSystem.DeathTranslations.Hypothermia.Id) return Hypothermia;

        return None;
    }
#endif

    public override string ToString()
    {
#if SERVER_IS_5 || SERVER_IS_6
        return this.Value;
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        return this.Value.name;
#elif SERVER_IS_11
        return this.Value.LogLabel;
#endif
    }
}
