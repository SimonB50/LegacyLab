using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-106 starts stalking (submerges). Available on v12+.
/// </summary>
/// <remarks>
/// Raised after the game's checks (cooldown, on the ground, enough vigor). Cancelling keeps SCP-106 above ground.
/// Leaving the stalk is not reported.
/// </remarks>
public class Scp106StalkingEventArgs
{
    public Scp106StalkingEventArgs(PlayerWrapper scp106)
    {
        Scp106 = scp106;
    }

    /// <summary>
    /// Gets the SCP-106 player.
    /// </summary>
    public PlayerWrapper Scp106 { get; }

    public bool IsAllowed { get; set; } = true;
}
