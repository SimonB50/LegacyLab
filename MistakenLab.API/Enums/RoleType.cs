namespace MistakenLab.API.Enums;
#if SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_11
using RoleTypes = global::RoleType;
#endif

public class RoleType
{
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
    internal RoleType(int value) { Value = value; }

    public int Value { get; private set; }
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_11
    internal RoleType(RoleTypes value) { Value = value; }

    public RoleTypes Value { get; private set; }
#endif

    public static RoleType None =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(-1);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.None);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.None);
#endif

    public static RoleType Scp173 =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(0);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp173);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp173);
#endif

    public static RoleType ClassD =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(1);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.ClassD);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.ClassD);
#endif

    public static RoleType Spectator =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(2);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Spectator);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Spectator);
#endif

    public static RoleType Scp106 =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(3);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp106);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp106);
#endif

    public static RoleType NtfScientist =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(4);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.NtfScientist);
#elif SERVER_IS_9 || SERVER_IS_10
        new RoleType(RoleTypes.NtfScientist);
#elif SERVER_IS_11
        new RoleType(RoleTypes.NtfSpecialist);
#endif

    public static RoleType NtfSpecialist => NtfScientist;

    public static RoleType Scp049 =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(5);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp049);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp049);
#endif

    public static RoleType Scientist =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(6);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scientist);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scientist);
#endif

    public static RoleType Scp079 =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(7);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp079);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp079);
#endif

    public static RoleType ChaosInsurgency =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(8);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.ChaosInsurgency);
#elif SERVER_IS_9 || SERVER_IS_10
        new RoleType(RoleTypes.ChaosInsurgency);
#elif SERVER_IS_11
        new RoleType(RoleTypes.ChaosRifleman);
#endif

    public static RoleType ChaosConscript =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        RoleType.ChaosInsurgency;
#elif SERVER_IS_11
        new RoleType(RoleTypes.ChaosConscript);
#endif

    public static RoleType Scp096 =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(9);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp096);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp096);
#endif

    public static RoleType Scp0492 =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(10);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp0492);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp0492);
#endif

    public static RoleType NtfLieutenant =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(11);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.NtfLieutenant);
#elif SERVER_IS_9 || SERVER_IS_10
        new RoleType(RoleTypes.NtfLieutenant);
#elif SERVER_IS_11
        new RoleType(RoleTypes.NtfSergeant);
#endif

    public static RoleType NtfSergeant => NtfLieutenant;

    public static RoleType NtfCommander =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(12);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.NtfCommander);
#elif SERVER_IS_9 || SERVER_IS_10
        new RoleType(RoleTypes.NtfCommander);
#elif SERVER_IS_11
        new RoleType(RoleTypes.NtfCaptain);
#endif

    public static RoleType NtfCaptain => NtfCommander;

    public static RoleType NtfCadet =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(13);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.NtfCadet);
#elif SERVER_IS_9 || SERVER_IS_10
        new RoleType(RoleTypes.NtfCadet);
#elif SERVER_IS_11
        new RoleType(RoleTypes.NtfPrivate);
#endif

    public static RoleType NtfPrivate => NtfCadet;

    public static RoleType Tutorial =>
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(14);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Tutorial);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Tutorial);
#endif

    public static RoleType FacilityGuard =>
#if SERVER_IS_5
        RoleType.None;
#elif SERVER_IS_6
        new RoleType(15);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.FacilityGuard);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.FacilityGuard);
#endif

    public static RoleType Scp93953 =>
#if SERVER_IS_5 || SERVER_IS_6
        RoleType.None;
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp93953);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp93953);
#endif

    public static RoleType Scp93989 =>
#if SERVER_IS_5 || SERVER_IS_6
        RoleType.None;
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp93989);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp93989);
#endif

    public static RoleType ChaosRifleman =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        RoleType.ChaosInsurgency;
#elif SERVER_IS_11
        new RoleType(RoleTypes.ChaosRifleman);
#endif

    public static RoleType ChaosRepressor =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        RoleType.ChaosInsurgency;
#elif SERVER_IS_11
        new RoleType(RoleTypes.ChaosRepressor);
#endif

    public static RoleType ChaosMarauder =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        RoleType.ChaosInsurgency;
#elif SERVER_IS_11
        new RoleType(RoleTypes.ChaosMarauder);
#endif

    public int ToInt()
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        return Value;
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        return (int)Value;
#endif
    }

    public static RoleType FromInt(int value)
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        return new RoleType(value);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        return new RoleType((RoleTypes)value);
#endif
    }
}
