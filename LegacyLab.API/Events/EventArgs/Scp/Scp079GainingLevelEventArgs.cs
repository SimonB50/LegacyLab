using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when an experience gain is about to level SCP-079 up. Available on v8+.
/// </summary>
/// <remarks>
/// Levels are the access tiers shown to the player (1 = first tier). When one gain skips several levels <see
/// cref="NewLevel"/> is the final one. Cancelling keeps the current level: the experience is capped just below the
/// next level's threshold. Forced level changes (RA, plugins) do not raise this event.
/// </remarks>
public class Scp079GainingLevelEventArgs
{
    public Scp079GainingLevelEventArgs(PlayerWrapper scp079, int currentLevel, int newLevel)
    {
        Scp079 = scp079;
        CurrentLevel = currentLevel;
        NewLevel = newLevel;
    }

    /// <summary>
    /// Gets the SCP-079 player.
    /// </summary>
    public PlayerWrapper Scp079 { get; }

    /// <summary>
    /// Gets SCP-079's current level (1 = first tier).
    /// </summary>
    public int CurrentLevel { get; }

    /// <summary>
    /// Gets the level SCP-079 will reach (1 = first tier).
    /// </summary>
    public int NewLevel { get; }

    public bool IsAllowed { get; set; } = true;
}
