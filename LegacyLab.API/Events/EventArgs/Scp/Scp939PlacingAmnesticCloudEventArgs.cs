using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-939 starts creating an amnestic cloud. Available on v12+.
/// </summary>
/// <remarks>
/// Raised when the ability is off cooldown. Cancelling prevents the cloud.
/// </remarks>
public class Scp939PlacingAmnesticCloudEventArgs
{
    public Scp939PlacingAmnesticCloudEventArgs(PlayerWrapper scp939)
    {
        Scp939 = scp939;
    }

    /// <summary>
    /// Gets the SCP-939 player.
    /// </summary>
    public PlayerWrapper Scp939 { get; }

    public bool IsAllowed { get; set; } = true;
}
