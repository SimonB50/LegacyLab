namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// Raised when a player walks through a wrong exit of the pocket dimension and is about to die. Available on v6+ (on
/// v5 the pocket dimension exits are handled by the client).
/// </summary>
/// <remarks>
/// Also raised for the correct exit when the game kills anyway (v6-v11: SCP-106 recontained; v12+: warhead detonated).
/// Cancelling keeps the player alive in the pocket dimension.
/// </remarks>
public class PlayerFailingEscapePocketDimensionEventArgs
{
    public PlayerFailingEscapePocketDimensionEventArgs(Features.Wrappers.Player player)
    {
        Player = player;
    }

    public Features.Wrappers.Player Player { get; }

    public bool IsAllowed { get; set; } = true;
}
