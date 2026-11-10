namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// Raised when a spectator's client reports that it switched to watching another player. Available on v11+.
/// </summary>
/// <remarks>
/// Informational: the client decides whom it watches, the server is only told afterwards. Before v11 the server is never
/// told, so the event is not raised. See also <see cref="Features.Wrappers.Player.SpectatedPlayer"/>.
/// </remarks>
public class PlayerChangedSpectatedPlayerEventArgs
{
    public PlayerChangedSpectatedPlayerEventArgs(Features.Wrappers.Player player, Features.Wrappers.Player oldTarget, Features.Wrappers.Player newTarget)
    {
        Player = player;
        OldTarget = oldTarget;
        NewTarget = newTarget;
    }

    /// <summary>
    /// Gets the spectator.
    /// </summary>
    public Features.Wrappers.Player Player { get; }

    /// <summary>
    /// Gets the previously watched player, or <see langword="null"/>.
    /// </summary>
    public Features.Wrappers.Player OldTarget { get; }

    /// <summary>
    /// Gets the newly watched player, or <see langword="null"/> (e.g. free camera).
    /// </summary>
    public Features.Wrappers.Player NewTarget { get; }
}
