using LegacyLab.API.Events.EventArgs.Server;

namespace LegacyLab.API.Events;

public partial class EventModule
{
    public virtual void OnWaitingForPlayers()
    {
    }

    public virtual void OnRemoteAdminCommandExecuting(RemoteAdminCommandExecutingEventArgs ev)
    {
    }

    public virtual void OnConsoleCommandExecuting(ConsoleCommandExecutingEventArgs ev)
    {
    }

    public virtual void OnBanIssuing(BanIssuingEventArgs ev)
    {
    }

    public virtual void OnBanIssued(BanIssuedEventArgs ev)
    {
    }

    public virtual void OnBanRevoking(BanRevokingEventArgs ev)
    {
    }

    public virtual void OnBanRevoked(BanRevokedEventArgs ev)
    {
    }
}
