#if SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
using RoleTypes = global::RoleType;
#elif SERVER_IS_12 || SERVER_IS_13
using PlayerRoles;
#endif

namespace MistakenLab.API.Enums;

public class RoleType
{
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
    internal RoleType(int value)
    {
        Value = value;
    }

    public int Value { get; private set; }
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
    internal RoleType(RoleTypes value)
    {
        Value = value;
    }

    public RoleTypes Value { get; private set; }
#elif SERVER_IS_12 || SERVER_IS_13
    internal RoleType(RoleTypeId value)
    {
        Value = value;
    }

    public RoleTypeId Value { get; private set; }
#endif

    public static RoleType None { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(-1);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.None);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.None);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.None);
#endif

    public static RoleType Scp173 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(0);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp173);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp173);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.Scp173);
#endif

    public static RoleType ClassD { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(1);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.ClassD);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.ClassD);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.ClassD);
#endif

    public static RoleType Spectator { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(2);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Spectator);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Spectator);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.Spectator);
#endif

    public static RoleType Scp106 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(3);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp106);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp106);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.Scp106);
#endif

    public static RoleType NtfScientist { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(4);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.NtfScientist);
#elif SERVER_IS_9 || SERVER_IS_10
        new RoleType(RoleTypes.NtfScientist);
#elif SERVER_IS_11
        new RoleType(RoleTypes.NtfSpecialist);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.NtfSpecialist);
#endif

    public static RoleType NtfSpecialist => NtfScientist;

    public static RoleType Scp049 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(5);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp049);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp049);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.Scp049);
#endif

    public static RoleType Scientist { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(6);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scientist);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scientist);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.Scientist);
#endif

    public static RoleType Scp079 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(7);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp079);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp079);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.Scp079);
#endif

    public static RoleType ChaosInsurgency { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(8);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.ChaosInsurgency);
#elif SERVER_IS_9 || SERVER_IS_10
        new RoleType(RoleTypes.ChaosInsurgency);
#elif SERVER_IS_11
        new RoleType(RoleTypes.ChaosRifleman);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.ChaosRifleman);
#endif

    public static RoleType ChaosConscript { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        RoleType.ChaosInsurgency;
#elif SERVER_IS_11
        new RoleType(RoleTypes.ChaosConscript);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.ChaosConscript);
#endif

    public static RoleType Scp096 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(9);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp096);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp096);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.Scp096);
#endif

    public static RoleType Scp0492 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(10);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp0492);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp0492);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.Scp0492);
#endif

    public static RoleType NtfLieutenant { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(11);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.NtfLieutenant);
#elif SERVER_IS_9 || SERVER_IS_10
        new RoleType(RoleTypes.NtfLieutenant);
#elif SERVER_IS_11
        new RoleType(RoleTypes.NtfSergeant);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.NtfSergeant);
#endif

    public static RoleType NtfSergeant => NtfLieutenant;

    public static RoleType NtfCommander { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(12);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.NtfCommander);
#elif SERVER_IS_9 || SERVER_IS_10
        new RoleType(RoleTypes.NtfCommander);
#elif SERVER_IS_11
        new RoleType(RoleTypes.NtfCaptain);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.NtfCaptain);
#endif

    public static RoleType NtfCaptain => NtfCommander;

    public static RoleType NtfCadet { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(13);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.NtfCadet);
#elif SERVER_IS_9 || SERVER_IS_10
        new RoleType(RoleTypes.NtfCadet);
#elif SERVER_IS_11
        new RoleType(RoleTypes.NtfPrivate);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.NtfPrivate);
#endif

    public static RoleType NtfPrivate => NtfCadet;

    public static RoleType Tutorial { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        new RoleType(14);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Tutorial);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Tutorial);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.Tutorial);
#endif

    public static RoleType FacilityGuard { get; } =
#if SERVER_IS_5
        RoleType.None;
#elif SERVER_IS_6
        new RoleType(15);
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.FacilityGuard);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.FacilityGuard);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.FacilityGuard);
#endif

    public static RoleType Scp93953 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        RoleType.None;
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp93953);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp93953);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.Scp939);
#endif

    public static RoleType Scp93989 { get; } =
#if SERVER_IS_5 || SERVER_IS_6
        RoleType.None;
#elif SERVER_IS_7 || SERVER_IS_8
        new RoleType(ClassTypes.Scp93989);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        new RoleType(RoleTypes.Scp93989);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.Scp939);
#endif

    public static RoleType Scp939 => Scp93953;

    public static RoleType ChaosRifleman { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        RoleType.ChaosInsurgency;
#elif SERVER_IS_11
        new RoleType(RoleTypes.ChaosRifleman);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.ChaosRifleman);
#endif

    public static RoleType ChaosRepressor { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        RoleType.ChaosInsurgency;
#elif SERVER_IS_11
        new RoleType(RoleTypes.ChaosRepressor);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.ChaosRepressor);
#endif

    public static RoleType ChaosMarauder { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        RoleType.ChaosInsurgency;
#elif SERVER_IS_11
        new RoleType(RoleTypes.ChaosMarauder);
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.ChaosMarauder);
#endif

    public static RoleType Overwatch { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        RoleType.None;
#elif SERVER_IS_12 || SERVER_IS_13
        new RoleType(RoleTypeId.Overwatch);
#endif

    public int ToInt()
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        return Value;
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        return (int)Value;
#endif
    }

    public static RoleType FromInt(int value)
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        return new RoleType(value);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        return new RoleType((RoleTypes)value);
#elif SERVER_IS_12 || SERVER_IS_13
        return new RoleType((RoleTypeId)value);
#endif
    }
}
