using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when a player becomes a target of SCP-096 (looked at its face or attacked it). Available on v10+.
/// </summary>
/// <remarks>
/// Raised while SCP-096 can receive targets. Cancelling keeps the player off the target list; the game checks targets
/// every frame, so a cancelled player is reported again while still looking. v5-v9 have no target list.
/// </remarks>
public class Scp096AddingTargetEventArgs
{
    public Scp096AddingTargetEventArgs(PlayerWrapper scp096, PlayerWrapper target)
    {
        Scp096 = scp096;
        Target = target;
    }

    /// <summary>
    /// Gets the SCP-096 player.
    /// </summary>
    public PlayerWrapper Scp096 { get; }

    /// <summary>
    /// Gets the player becoming a target.
    /// </summary>
    public PlayerWrapper Target { get; }

    public bool IsAllowed { get; set; } = true;
}
