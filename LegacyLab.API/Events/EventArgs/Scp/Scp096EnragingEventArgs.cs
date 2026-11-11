namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-096 starts to enrage (the start of the scream/wind-up). Available on all versions.
/// </summary>
/// <remarks>
/// v5-v9: when looking at SCP-096 fills its rage meter; v10-v11: when the wind-up starts (also from the RA command);
/// v12+: when SCP-096 enrages after being looked at. Cancelling keeps SCP-096 calm (v5-v9: the rage meter is reset;
/// v10-v11: its targets are cleared). Looking at it again raises the event again.
/// </remarks>
public class Scp096EnragingEventArgs
{
    public Scp096EnragingEventArgs(Features.Wrappers.Player scp096)
    {
        Scp096 = scp096;
    }

    /// <summary>
    /// Gets the SCP-096 player.
    /// </summary>
    public Features.Wrappers.Player Scp096 { get; }

    public bool IsAllowed { get; set; } = true;
}
