namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerChangingRoleEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public Enums.RoleType OldRole { get; }

    public Enums.RoleType NewRole { get; set; }

    public bool IsLite { get; }

    public bool IsEscaped { get; }

    public bool IsAllowed { get; set; } = true;

    public PlayerChangingRoleEventArgs(
        Features.Wrappers.Player player,
        Enums.RoleType oldRole,
        Enums.RoleType newRole,
        bool isLite = false,
        bool isEscaped = false)
    {
        Player = player;
        OldRole = oldRole ?? Enums.RoleType.None;
        NewRole = newRole ?? Enums.RoleType.None;
        IsLite = isLite;
        IsEscaped = isEscaped;
    }
}
