using System;
using System.Collections.Generic;

#if SERVER_LE_11
using BaseTeam = global::Team;
#elif SERVER_GE_12
using BaseTeam = PlayerRoles.Team;
#endif

namespace LegacyLab.API.Enums;

public class Team : IEquatable<Team>
{
    private static readonly Dictionary<string, Func<Team>> NamedTeams = new(StringComparer.OrdinalIgnoreCase)
    {
        { "none", () => None },
        { "scps", () => SCPs },
        { "scp", () => SCPs },
        { "foundationforces", () => FoundationForces },
        { "mtf", () => FoundationForces },
        { "ntf", () => FoundationForces },
        { "ninetailedfox", () => FoundationForces },
        { "chaosinsurgency", () => ChaosInsurgency },
        { "chaos", () => ChaosInsurgency },
        { "chi", () => ChaosInsurgency },
        { "ci", () => ChaosInsurgency },
        { "scientists", () => Scientists },
        { "scientist", () => Scientists },
        { "rsc", () => Scientists },
        { "classd", () => ClassD },
        { "cdp", () => ClassD },
        { "d", () => ClassD },
        { "dead", () => Dead },
        { "rip", () => Dead },
        { "spectator", () => Dead },
        { "otheralive", () => OtherAlive },
        { "tutorial", () => OtherAlive },
        { "tut", () => OtherAlive },
        { "flamingos", () => Flamingos },
        { "flamingo", () => Flamingos },
    };

    internal Team(BaseTeam value)
    {
        Value = value;
    }

    public BaseTeam Value { get; private set; }

    // Getters such as Player.RoleType/Team are read constantly by plugins; instances are immutable and compared by
    // value, so one shared instance per value replaces an allocation per read.
    private static readonly Dictionary<int, Team> Cache = new();

    internal static Team Of(BaseTeam value)
    {
        int key = (int)value;
        if (!Cache.TryGetValue(key, out Team result))
        {
            result = new Team(value);
            Cache[key] = result;
        }

        return result;
    }

    public static Team None { get; } = new Team(unchecked((BaseTeam)(-1)));

    public static Team SCPs { get; } =
#if SERVER_GE_12
        new Team(BaseTeam.SCPs);
#else
        new Team(BaseTeam.SCP);
#endif

    public static Team SCP => SCPs;

    public static Team FoundationForces { get; } =
#if SERVER_GE_12
        new Team(BaseTeam.FoundationForces);
#else
        new Team(BaseTeam.MTF);
#endif

    public static Team MTF => FoundationForces;

    public static Team ChaosInsurgency { get; } =
#if SERVER_GE_12
        new Team(BaseTeam.ChaosInsurgency);
#else
        new Team(BaseTeam.CHI);
#endif

    public static Team CHI => ChaosInsurgency;

    public static Team Scientists { get; } =
#if SERVER_GE_12
        new Team(BaseTeam.Scientists);
#else
        new Team(BaseTeam.RSC);
#endif

    public static Team RSC => Scientists;

    public static Team ClassD { get; } =
#if SERVER_GE_12
        new Team(BaseTeam.ClassD);
#else
        new Team(BaseTeam.CDP);
#endif

    public static Team CDP => ClassD;

    public static Team Dead { get; } =
#if SERVER_GE_12
        new Team(BaseTeam.Dead);
#else
        new Team(BaseTeam.RIP);
#endif

    public static Team RIP => Dead;

    public static Team OtherAlive { get; } =
#if SERVER_GE_12
        new Team(BaseTeam.OtherAlive);
#else
        new Team(BaseTeam.TUT);
#endif

    public static Team Tutorial => OtherAlive;

    public static Team TUT => OtherAlive;

    public static Team Flamingos { get; } =
#if SERVER_GE_13
        new Team((BaseTeam)7);
#else
        None;
#endif

    public static implicit operator BaseTeam(Team team) => team != null ? team.Value : Dead.Value;

    public static implicit operator Team(BaseTeam value) => new(value);

    public static bool operator ==(Team left, Team right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (ReferenceEquals(left, null) || ReferenceEquals(right, null))
            return false;
        return left.ToInt() == right.ToInt();
    }

    public static bool operator !=(Team left, Team right) => !(left == right);

    public static Team FromInt(int value) => new((BaseTeam)value);

    public static bool TryParse(string input, out Team team)
    {
        team = None;
        if (string.IsNullOrEmpty(input))
            return false;

        string trimmed = input.Trim();
        if (int.TryParse(trimmed, out int id))
        {
            if (id < -1)
                return false;
            team = FromInt(id);
            return true;
        }

        if (NamedTeams.TryGetValue(trimmed, out Func<Team> factory))
        {
            team = factory();
            return team != None || string.Equals(trimmed, "none", StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    public int ToInt() => Value == unchecked((BaseTeam)(-1)) ? -1 : (int)Value;

    public bool Equals(Team other)
    {
        if (ReferenceEquals(other, null))
            return false;
        if (ReferenceEquals(this, other))
            return true;
        return ToInt() == other.ToInt();
    }

    public override bool Equals(object obj) => obj is Team other && Equals(other);

    public override int GetHashCode() => ToInt().GetHashCode();

    public override string ToString()
    {
        return ToInt() switch
        {
            -1 => "None",
            0 => "SCPs",
            1 => "FoundationForces",
            2 => "ChaosInsurgency",
            3 => "Scientists",
            4 => "ClassD",
            5 => "Dead",
            6 => "OtherAlive",
            7 => "Flamingos",
            _ => Value.ToString(),
        };
    }
}
