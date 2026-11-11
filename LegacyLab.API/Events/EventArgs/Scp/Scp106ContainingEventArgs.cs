namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when a player presses the femur breaker button to recontain SCP-106. Available on v5-v11 (the femur
/// breaker was removed from the game in v12).
/// </summary>
/// <remarks>
/// Raised after the game's checks (a player is in the lure cage, the breaker was not used yet, range, ...). Cancelling
/// prevents the recontainment; the button can be pressed again. On v7+ the game does nothing when every SCP-106 is in
/// god mode, and the event is not raised then.
/// </remarks>
public class Scp106ContainingEventArgs
{
    public Scp106ContainingEventArgs(Features.Wrappers.Player player)
    {
        Player = player;
    }

    /// <summary>
    /// Gets the player who pressed the button.
    /// </summary>
    public Features.Wrappers.Player Player { get; }

    public bool IsAllowed { get; set; } = true;
}
