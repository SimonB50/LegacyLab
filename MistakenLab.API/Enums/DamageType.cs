namespace MistakenLab.API.Enums;

public class DamageType
{
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
    private DamageType(string value) { Value = value; }

    public string Value { get; private set; }
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
    private DamageType(DamageTypes.DamageType value) { Value = value; }

    public DamageTypes.DamageType Value { get; private set; }
#endif

    public static DamageType None =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("NONE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.None);
#endif

    public static DamageType Lure =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("LURE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Lure);
#endif

    public static DamageType Nuke =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("NUKE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Nuke);
#endif

    public static DamageType Wall =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("WALL");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Wall);
#endif

    public static DamageType Decont =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("DECONT");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Decont);
#endif

    public static DamageType Tesla =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("TESLA");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Tesla);
#endif

    public static DamageType Falldown =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("FALLDOWN");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Falldown);
#endif

    public static DamageType Flying =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("Flying detection");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Flying);
#endif

    public static DamageType FriendlyFireDetector =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_11
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.FriendlyFireDetector);
#endif

    public static DamageType Recontainment =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_11
        DamageType.None;
#elif SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Recontainment);
#endif

    public static DamageType Bleeding =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_11
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.Bleeding);
#endif

    public static DamageType Poison =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_11
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.Poison);
#endif

    public static DamageType Asphyxiation =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_11
        DamageType.None;
#elif SERVER_IS_10
        new DamageType(DamageTypes.Asphyxiation);
#endif

    public static DamageType Contain =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("CONTAIN");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Contain);
#endif

    public static DamageType Pocket =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("POCKET");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Pocket);
#endif

    public static DamageType RagdollLess =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("RAGDOLL-LESS");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.RagdollLess);
#endif

    public static DamageType Com15 =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("Weapon:0");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Com15);
#endif

    public static DamageType P90 =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("Weapon:1");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.P90);
#endif

    public static DamageType E11StandardRifle =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("Weapon:2");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.E11StandardRifle);
#endif

    public static DamageType Mp7 =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("Weapon:3");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Mp7);
#endif

    public static DamageType Logicer =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("Weapon:4");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Logicer);
#endif

    public static DamageType Usp =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_11
        DamageType.None;
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Usp);
#endif

    public static DamageType MicroHid =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_11
        DamageType.None;
#elif SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.MicroHid);
#endif

    public static DamageType Grenade =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("GRENADE");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Grenade);
#endif

    public static DamageType Scp049 =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("SCP:049");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp049);
#endif

    public static DamageType Scp0492 =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("SCP:0492");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp0492);
#endif

    public static DamageType Scp096 =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("SCP:096");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp096);
#endif

    public static DamageType Scp106 =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("SCP:106");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp106);
#endif

    public static DamageType Scp173 =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("SCP:173");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp173);
#endif

    public static DamageType Scp939 =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        new DamageType("SCP:939");
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp939);
#endif

    public static DamageType Scp207 =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_11
        DamageType.None;
#elif SERVER_IS_9 || SERVER_IS_10
        new DamageType(DamageTypes.Scp207);
#endif

    public override string ToString()
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_11
        return Value;
#elif SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        return Value.name;
#endif
    }
}
