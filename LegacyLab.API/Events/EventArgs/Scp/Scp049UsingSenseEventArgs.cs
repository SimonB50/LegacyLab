using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-049 marks a target with its Sense ability. Available on v12+.
/// </summary>
/// <remarks>
/// Raised after the game's checks (cooldown, the target is visible). Cancelling prevents the mark; the ability stays
/// ready.
/// </remarks>
public class Scp049UsingSenseEventArgs
{
    public Scp049UsingSenseEventArgs(PlayerWrapper scp049, PlayerWrapper target)
    {
        Scp049 = scp049;
        Target = target;
    }

    /// <summary>
    /// Gets the SCP-049 player.
    /// </summary>
    public PlayerWrapper Scp049 { get; }

    /// <summary>
    /// Gets the marked player.
    /// </summary>
    public PlayerWrapper Target { get; }

    public bool IsAllowed { get; set; } = true;
}
