using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-079 gains experience. Available on v8+.
/// </summary>
/// <remarks>
/// Raised for every experience gain (kills, interactions, generators, ...). <see cref="Amount"/> can be changed; when
/// the new total reaches the next level, <see cref="ScpEvents.Scp079GainingLevel"/> is raised right after this event.
/// v12+: the game uses whole numbers, the amount is rounded.
/// </remarks>
public class Scp079GainingExperienceEventArgs
{
    public Scp079GainingExperienceEventArgs(PlayerWrapper scp079, float amount)
    {
        Scp079 = scp079;
        Amount = amount;
    }

    /// <summary>
    /// Gets the SCP-079 player.
    /// </summary>
    public PlayerWrapper Scp079 { get; }

    /// <summary>
    /// Gets or sets the amount of experience to grant.
    /// </summary>
    public float Amount { get; set; }

    public bool IsAllowed { get; set; } = true;
}
