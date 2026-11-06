namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerEscapingEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public Enums.RoleType OldRole { get; }

    public Enums.RoleType NewRole { get; set; }

    public bool IsAllowed { get; set; } = true;

    public PlayerEscapingEventArgs(Features.Wrappers.Player player, Enums.RoleType oldRole, Enums.RoleType newRole)
    {
        Player = player;
        OldRole = oldRole ?? Enums.RoleType.None;
        NewRole = newRole ?? Enums.RoleType.None;
    }
}
