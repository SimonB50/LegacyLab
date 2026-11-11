namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// Raised when a player walks through the exit of the pocket dimension and is about to be teleported out. Available
/// on v6+ (on v5 the pocket dimension exits are handled by the client).
/// </summary>
/// <remarks>Cancelling keeps the player in the pocket dimension.</remarks>
public class PlayerEscapingPocketDimensionEventArgs
{
    public PlayerEscapingPocketDimensionEventArgs(Features.Wrappers.Player player)
    {
        Player = player;
    }

    public Features.Wrappers.Player Player { get; }

    public bool IsAllowed { get; set; } = true;
}
