namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerEscapedEventArgs
{
    public Features.Wrappers.Player Player { get; }

    public Enums.RoleType OldRole { get; }

    public Enums.RoleType NewRole { get; }

    public PlayerEscapedEventArgs(Features.Wrappers.Player player, Enums.RoleType oldRole, Enums.RoleType newRole)
    {
        Player = player;
        OldRole = oldRole ?? Enums.RoleType.None;
        NewRole = newRole ?? Enums.RoleType.None;
    }
}
