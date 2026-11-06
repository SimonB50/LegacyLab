namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerChangedRoleEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public Enums.RoleType OldRole { get; }

    public Enums.RoleType NewRole { get; }

    public bool IsLite { get; }

    public bool IsEscaped { get; }

    public PlayerChangedRoleEventArgs(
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
