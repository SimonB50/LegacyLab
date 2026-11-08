using System;
using System.Collections.Generic;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using BaseRoomName = MapGeneration.RoomName;
#else
using BaseRoomName = int;
#endif

namespace MistakenLab.API.Enums;

/// <summary>
/// Version-agnostic smart enum representing rooms in the facility.
/// </summary>
public sealed class RoomType : IEquatable<RoomType>
{
    private static readonly Dictionary<string, RoomType> ByName = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<int, RoomType> ByValue = new();

    public static readonly RoomType Unknown = new(0, "Unknown", ZoneType.Unknown);

    // Light Containment
    public static readonly RoomType LczClassD = new(1, "LczClassD", ZoneType.LightContainment);
    public static readonly RoomType Lcz914 = new(2, "Lcz914", ZoneType.LightContainment);
    public static readonly RoomType LczArmory = new(3, "LczArmory", ZoneType.LightContainment);
    public static readonly RoomType LczToilets = new(4, "LczToilets", ZoneType.LightContainment);
    public static readonly RoomType Lcz173 = new(5, "Lcz173", ZoneType.LightContainment);
    public static readonly RoomType LczGlassroom = new(6, "LczGlassroom", ZoneType.LightContainment);
    public static readonly RoomType LczGreenhouse = new(7, "LczGreenhouse", ZoneType.LightContainment);
    public static readonly RoomType LczAirlock = new(8, "LczAirlock", ZoneType.LightContainment);
    public static readonly RoomType LczCheckpointA = new(9, "LczCheckpointA", ZoneType.LightContainment);
    public static readonly RoomType LczCheckpointB = new(10, "LczCheckpointB", ZoneType.LightContainment);
    public static readonly RoomType LczStraight = new(11, "LczStraight", ZoneType.LightContainment);
    public static readonly RoomType LczCurve = new(12, "LczCurve", ZoneType.LightContainment);
    public static readonly RoomType LczTCross = new(13, "LczTCross", ZoneType.LightContainment);
    public static readonly RoomType LczCrossing = new(14, "LczCrossing", ZoneType.LightContainment);
    public static readonly RoomType Lcz330 = new(15, "Lcz330", ZoneType.LightContainment);

    // Heavy Containment
    public static readonly RoomType Hcz049 = new(20, "Hcz049", ZoneType.HeavyContainment);
    public static readonly RoomType Hcz079 = new(21, "Hcz079", ZoneType.HeavyContainment);
    public static readonly RoomType Hcz096 = new(22, "Hcz096", ZoneType.HeavyContainment);
    public static readonly RoomType Hcz106 = new(23, "Hcz106", ZoneType.HeavyContainment);
    public static readonly RoomType Hcz939 = new(24, "Hcz939", ZoneType.HeavyContainment);
    public static readonly RoomType HczMicroHID = new(25, "HczMicroHID", ZoneType.HeavyContainment);
    public static readonly RoomType HczArmory = new(26, "HczArmory", ZoneType.HeavyContainment);
    public static readonly RoomType HczServers = new(27, "HczServers", ZoneType.HeavyContainment);
    public static readonly RoomType HczTesla = new(28, "HczTesla", ZoneType.HeavyContainment);
    public static readonly RoomType HczWarhead = new(29, "HczWarhead", ZoneType.HeavyContainment);
    public static readonly RoomType HczCheckpointA = new(30, "HczCheckpointA", ZoneType.HeavyContainment);
    public static readonly RoomType HczCheckpointB = new(31, "HczCheckpointB", ZoneType.HeavyContainment);
    public static readonly RoomType HczStraight = new(32, "HczStraight", ZoneType.HeavyContainment);
    public static readonly RoomType HczCurve = new(33, "HczCurve", ZoneType.HeavyContainment);
    public static readonly RoomType HczTCross = new(34, "HczTCross", ZoneType.HeavyContainment);
    public static readonly RoomType HczCrossing = new(35, "HczCrossing", ZoneType.HeavyContainment);

    // Entrance Zone
    public static readonly RoomType EzGateA = new(40, "EzGateA", ZoneType.Entrance);
    public static readonly RoomType EzGateB = new(41, "EzGateB", ZoneType.Entrance);
    public static readonly RoomType EzIntercom = new(42, "EzIntercom", ZoneType.Entrance);
    public static readonly RoomType EzRedroom = new(43, "EzRedroom", ZoneType.Entrance);
    public static readonly RoomType EzEvacShelter = new(44, "EzEvacShelter", ZoneType.Entrance);
    public static readonly RoomType EzOfficeStoried = new(45, "EzOfficeStoried", ZoneType.Entrance);
    public static readonly RoomType EzOfficeLarge = new(46, "EzOfficeLarge", ZoneType.Entrance);
    public static readonly RoomType EzOfficeSmall = new(47, "EzOfficeSmall", ZoneType.Entrance);
    public static readonly RoomType EzCollapsedTunnel = new(48, "EzCollapsedTunnel", ZoneType.Entrance);
    public static readonly RoomType EzCheckpointA = new(49, "EzCheckpointA", ZoneType.Entrance);
    public static readonly RoomType EzCheckpointB = new(50, "EzCheckpointB", ZoneType.Entrance);
    public static readonly RoomType EzStraight = new(51, "EzStraight", ZoneType.Entrance);
    public static readonly RoomType EzCurve = new(52, "EzCurve", ZoneType.Entrance);
    public static readonly RoomType EzTCross = new(53, "EzTCross", ZoneType.Entrance);
    public static readonly RoomType EzCrossing = new(54, "EzCrossing", ZoneType.Entrance);

    // Other
    public static readonly RoomType Surface = new(60, "Surface", ZoneType.Surface);
    public static readonly RoomType Pocket = new(61, "Pocket", ZoneType.PocketDimension);

    private RoomType(int value, string name, ZoneType zone)
    {
        Value = value;
        Name = name;
        Zone = zone;
        ByName[name] = this;
        ByValue[value] = this;
    }

    public int Value { get; }

    public string Name { get; }

    public ZoneType Zone { get; }

    public static IEnumerable<RoomType> All => ByValue.Values;

    public static RoomType FromValue(int value)
    {
        if (ByValue.TryGetValue(value, out RoomType roomType))
            return roomType;

        return Unknown;
    }

    public static bool TryParse(string name, out RoomType result)
    {
        if (string.IsNullOrEmpty(name))
        {
            result = Unknown;
            return false;
        }

        if (ByName.TryGetValue(name, out result))
            return true;

        string clean = name.Replace("_", string.Empty).Replace("-", string.Empty).Replace(" ", string.Empty);
        foreach (KeyValuePair<string, RoomType> kv in ByName)
        {
            string candidateClean = kv.Key.Replace("_", string.Empty).Replace("-", string.Empty);
            if (string.Equals(clean, candidateClean, StringComparison.OrdinalIgnoreCase))
            {
                result = kv.Value;
                return true;
            }
        }

        result = Unknown;
        return false;
    }

    public static RoomType ParseFromLabel(string label) => ParseFromLabel(label, ZoneType.Unknown);

    public static RoomType ParseFromLabel(string label, ZoneType zone)
    {
        if (string.IsNullOrEmpty(label))
            return Unknown;

        if (TryParse(label, out RoomType direct))
            return direct;

        string lower = label.ToLowerInvariant();

        // Containment Breach / Legacy room names
        if (lower == "start" || lower.Contains("classd") || lower.Contains("clas_d") || lower.Contains("class_d"))
            return LczClassD;
        if (lower.Contains("914"))
            return Lcz914;
        if (lower.Contains("173"))
            return Lcz173;
        if (lower.Contains("330") || lower.Contains("roompj"))
            return Lcz330;
        if (lower.Contains("room2closets") || lower.Contains("toilet") || lower.Contains("restroom"))
            return LczToilets;
        if (lower.Contains("room2doors") || lower.Contains("airlock"))
            return LczAirlock;
        if (lower.Contains("room2z3") || lower.Contains("plant") || lower.Contains("greenhouse"))
            return LczGreenhouse;
        if (lower.Contains("glass") || lower.Contains("computer"))
            return LczGlassroom;
        if (lower.Contains("armory") || lower.Contains("room2armory"))
            return zone == ZoneType.HeavyContainment ? HczArmory : LczArmory;

        if (lower.Contains("049"))
            return Hcz049;
        if (lower.Contains("079"))
            return Hcz079;
        if (lower.Contains("096"))
            return Hcz096;
        if (lower.Contains("106"))
            return Hcz106;
        if (lower.Contains("939"))
            return Hcz939;
        if (lower.Contains("room2nuke") || lower.Contains("nuke") || lower.Contains("warhead") || lower.Contains("alpha"))
            return HczWarhead;
        if (lower.Contains("room2tesla") || lower.Contains("tesla"))
            return HczTesla;
        if (lower.Contains("hid") || lower.Contains("micro"))
            return HczMicroHID;
        if (lower.Contains("room2servers") || lower.Contains("server"))
            return HczServers;

        if (lower.Contains("gatea") || lower.Contains("gate_a") || lower.Contains("room2gatea"))
            return EzGateA;
        if (lower.Contains("gateb") || lower.Contains("gate_b") || lower.Contains("room2gateb"))
            return EzGateB;
        if (lower.Contains("room2intercom") || lower.Contains("intercom"))
            return EzIntercom;
        if (lower.Contains("red") || lower.Contains("redroom"))
            return EzRedroom;
        if (lower.Contains("room2shelter") || lower.Contains("evac") || lower.Contains("shelter"))
            return EzEvacShelter;
        if (lower.Contains("office") && lower.Contains("storied"))
            return EzOfficeStoried;
        if (lower.Contains("office") && lower.Contains("large"))
            return EzOfficeLarge;
        if (lower.Contains("office") && lower.Contains("small"))
            return EzOfficeSmall;
        if (lower.Contains("room2tunnel") || lower.Contains("collapsed"))
            return EzCollapsedTunnel;

        if (lower.Contains("surface") || lower.Contains("outside") || lower.Contains("yard"))
            return Surface;
        if (lower.Contains("pocket"))
            return Pocket;

        // Corridor shapes by zone
        if (lower.Contains("room4") || lower.Contains("crossing") || lower.Contains("cross") || lower.Contains("4way") || lower.Contains("four"))
        {
            if (zone == ZoneType.Entrance || lower.Contains("ez") || lower.Contains("ent"))
                return EzCrossing;
            if (zone == ZoneType.HeavyContainment || lower.Contains("hcz") || lower.Contains("heavy"))
                return HczCrossing;
            return LczCrossing;
        }

        if (lower.Contains("room3") || lower.Contains("tcross") || lower.Contains("3way") || lower.Contains("three"))
        {
            if (zone == ZoneType.Entrance || lower.Contains("ez") || lower.Contains("ent"))
                return EzTCross;
            if (zone == ZoneType.HeavyContainment || lower.Contains("hcz") || lower.Contains("heavy"))
                return HczTCross;
            return LczTCross;
        }

        if (lower.Contains("room2c") || lower.Contains("curve"))
        {
            if (zone == ZoneType.Entrance || lower.Contains("ez") || lower.Contains("ent"))
                return EzCurve;
            if (zone == ZoneType.HeavyContainment || lower.Contains("hcz") || lower.Contains("heavy"))
                return HczCurve;
            return LczCurve;
        }

        if (lower.Contains("room2checkpoint") || lower.Contains("chkp") || lower.Contains("checkpoint"))
        {
            if (zone == ZoneType.Entrance || lower.Contains("ez") || lower.Contains("ent"))
                return EzCheckpointA;
            if (zone == ZoneType.HeavyContainment || lower.Contains("hcz") || lower.Contains("heavy"))
                return HczCheckpointA;
            return LczCheckpointA;
        }

        if (lower.Contains("room2") || lower.Contains("straight"))
        {
            if (zone == ZoneType.Entrance || lower.Contains("ez") || lower.Contains("ent"))
                return EzStraight;
            if (zone == ZoneType.HeavyContainment || lower.Contains("hcz") || lower.Contains("heavy"))
                return HczStraight;
            return LczStraight;
        }

        return Unknown;
    }

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public static implicit operator RoomType(BaseRoomName roomName)
    {
        return roomName switch
        {
            BaseRoomName.LczClassDSpawn => LczClassD,
            BaseRoomName.LczComputerRoom => LczGlassroom,
            BaseRoomName.LczCheckpointA => LczCheckpointA,
            BaseRoomName.LczCheckpointB => LczCheckpointB,
            BaseRoomName.LczToilets => LczToilets,
            BaseRoomName.LczArmory => LczArmory,
            BaseRoomName.Lcz173 => Lcz173,
            BaseRoomName.LczGlassroom => LczGlassroom,
            BaseRoomName.Lcz330 => Lcz330,
            BaseRoomName.Lcz914 => Lcz914,
            BaseRoomName.LczGreenhouse => LczGreenhouse,
            BaseRoomName.LczAirlock => LczAirlock,
            BaseRoomName.HczCheckpointToEntranceZone => HczCheckpointA,
            BaseRoomName.HczCheckpointA => HczCheckpointA,
            BaseRoomName.HczCheckpointB => HczCheckpointB,
            BaseRoomName.HczWarhead => HczWarhead,
            BaseRoomName.Hcz049 => Hcz049,
            BaseRoomName.Hcz079 => Hcz079,
            BaseRoomName.Hcz096 => Hcz096,
            BaseRoomName.Hcz106 => Hcz106,
            BaseRoomName.Hcz939 => Hcz939,
            BaseRoomName.HczMicroHID => HczMicroHID,
            BaseRoomName.HczArmory => HczArmory,
            BaseRoomName.HczServers => HczServers,
            BaseRoomName.HczTesla => HczTesla,
            BaseRoomName.EzCollapsedTunnel => EzCollapsedTunnel,
            BaseRoomName.EzGateA => EzGateA,
            BaseRoomName.EzGateB => EzGateB,
            BaseRoomName.EzRedroom => EzRedroom,
            BaseRoomName.EzEvacShelter => EzEvacShelter,
            BaseRoomName.EzIntercom => EzIntercom,
            BaseRoomName.EzOfficeStoried => EzOfficeStoried,
            BaseRoomName.EzOfficeLarge => EzOfficeLarge,
            BaseRoomName.EzOfficeSmall => EzOfficeSmall,
            BaseRoomName.Outside => Surface,
            BaseRoomName.Pocket => Pocket,
            _ => Unknown,
        };
    }

    public static implicit operator BaseRoomName(RoomType roomType)
    {
        if (roomType == null)
            return BaseRoomName.Unnamed;

        return roomType.Value switch
        {
            1 => BaseRoomName.LczClassDSpawn,
            2 => BaseRoomName.Lcz914,
            3 => BaseRoomName.LczArmory,
            4 => BaseRoomName.LczToilets,
            5 => BaseRoomName.Lcz173,
            6 => BaseRoomName.LczGlassroom,
            7 => BaseRoomName.LczGreenhouse,
            8 => BaseRoomName.LczAirlock,
            9 => BaseRoomName.LczCheckpointA,
            10 => BaseRoomName.LczCheckpointB,
            15 => BaseRoomName.Lcz330,
            20 => BaseRoomName.Hcz049,
            21 => BaseRoomName.Hcz079,
            22 => BaseRoomName.Hcz096,
            23 => BaseRoomName.Hcz106,
            24 => BaseRoomName.Hcz939,
            25 => BaseRoomName.HczMicroHID,
            26 => BaseRoomName.HczArmory,
            27 => BaseRoomName.HczServers,
            28 => BaseRoomName.HczTesla,
            29 => BaseRoomName.HczWarhead,
            30 => BaseRoomName.HczCheckpointA,
            31 => BaseRoomName.HczCheckpointB,
            40 => BaseRoomName.EzGateA,
            41 => BaseRoomName.EzGateB,
            42 => BaseRoomName.EzIntercom,
            43 => BaseRoomName.EzRedroom,
            44 => BaseRoomName.EzEvacShelter,
            45 => BaseRoomName.EzOfficeStoried,
            46 => BaseRoomName.EzOfficeLarge,
            47 => BaseRoomName.EzOfficeSmall,
            48 => BaseRoomName.EzCollapsedTunnel,
            60 => BaseRoomName.Outside,
            61 => BaseRoomName.Pocket,
            _ => BaseRoomName.Unnamed,
        };
    }
#endif

    public static bool operator ==(RoomType left, RoomType right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (ReferenceEquals(left, null) || ReferenceEquals(right, null))
            return false;
        return left.Value == right.Value;
    }

    public static bool operator !=(RoomType left, RoomType right) => !(left == right);

    public bool Equals(RoomType other)
    {
        if (ReferenceEquals(other, null))
            return false;
        if (ReferenceEquals(this, other))
            return true;
        return Value == other.Value;
    }

    public override bool Equals(object obj) => obj is RoomType other && Equals(other);

    public override int GetHashCode() => Value;

    public override string ToString() => Name;
}
