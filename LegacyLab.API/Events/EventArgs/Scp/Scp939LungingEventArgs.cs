using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-939's lunge reaches the server. Available on v12+.
/// </summary>
/// <remarks>
/// Raised when the lunge is accepted (ready or already triggered), before the hit checks. Contains the player the
/// client reports as hit (<see langword="null"/> for a miss). Cancelling drops the lunge: no damage. The lunge
/// animation is client-predicted and still plays for SCP-939.
/// </remarks>
public class Scp939LungingEventArgs
{
    public Scp939LungingEventArgs(PlayerWrapper scp939, PlayerWrapper target)
    {
        Scp939 = scp939;
        Target = target;
    }

    /// <summary>
    /// Gets the SCP-939 player.
    /// </summary>
    public PlayerWrapper Scp939 { get; }

    /// <summary>
    /// Gets the player the lunge hit, or <see langword="null"/> for a miss.
    /// </summary>
    public PlayerWrapper Target { get; }

    public bool IsAllowed { get; set; } = true;
}
