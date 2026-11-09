using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Features;

namespace LegacyLab.Template;

/// <summary>
/// Event handlers for LegacyLab.Template.
/// </summary>
public class Events : EventModule
{
    /// <inheritdoc />
    public override void OnPlayerJoined(PlayerJoinedEventArgs ev)
    {
        ConsoleLogger.Info($"Player joined: {ev.Player.Nickname} ({ev.Player.Id})");
    }
}
