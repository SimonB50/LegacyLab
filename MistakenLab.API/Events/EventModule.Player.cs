using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events;

public partial class EventModule
{
    public virtual void OnPlayerJoined(PlayerJoinedEventArgs ev)
    {
    }

    public virtual void OnPlayerLeft(PlayerLeftEventArgs ev)
    {
    }

    public virtual void OnPlayerBanning(PlayerBanningEventArgs ev)
    {
    }

    public virtual void OnPlayerBanned(PlayerBannedEventArgs ev)
    {
    }
}
