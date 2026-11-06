using MistakenLab.API.Events;
using MistakenLab.API.Events.EventArgs.Player;
using MistakenLab.API.Features;

namespace MistakenLab.Template;

/// <summary>
/// Event handlers for MistakenLab.Template.
/// </summary>
public class Events : EventModule
{
    /// <inheritdoc />
    public override void OnPlayerJoined(PlayerJoinedEventArgs ev)
    {
        ConsoleLogger.Info($"Player joined: {ev.Player.Nickname} ({ev.Player.Id})");
    }
}
