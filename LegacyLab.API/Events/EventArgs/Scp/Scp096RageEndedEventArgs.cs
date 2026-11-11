namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-096's rage ends and it starts calming down. Available on all versions. Informational.
/// </summary>
/// <remarks>
/// v5-v9: when the rage meter runs out; v10-v11: when the rage time runs out; v12+: whenever the game switches SCP-096
/// from enraged to calming. Not raised when SCP-096 dies or changes role while enraged.
/// </remarks>
public class Scp096RageEndedEventArgs
{
    public Scp096RageEndedEventArgs(Features.Wrappers.Player scp096)
    {
        Scp096 = scp096;
    }

    /// <summary>
    /// Gets the SCP-096 player.
    /// </summary>
    public Features.Wrappers.Player Scp096 { get; }
}
