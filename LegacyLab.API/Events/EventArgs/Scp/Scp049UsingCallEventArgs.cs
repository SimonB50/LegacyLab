using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-049 uses its Call ability (buffs SCP-049-2). Available on v12+.
/// </summary>
/// <remarks>
/// Raised after the cooldown check. Cancelling prevents the call.
/// </remarks>
public class Scp049UsingCallEventArgs
{
    public Scp049UsingCallEventArgs(PlayerWrapper scp049)
    {
        Scp049 = scp049;
    }

    /// <summary>
    /// Gets the SCP-049 player.
    /// </summary>
    public PlayerWrapper Scp049 { get; }

    public bool IsAllowed { get; set; } = true;
}
