using System;

using LegacyLab.API.Events.EventArgs.Server;

namespace LegacyLab.API.Events;

public class ServerEvents
{
    public static event Action WaitingForPlayers;

    public static event Action<RemoteAdminCommandExecutingEventArgs> RemoteAdminCommandExecuting;

    public static event Action<ConsoleCommandExecutingEventArgs> ConsoleCommandExecuting;

    public static event Action<BanIssuingEventArgs> BanIssuing;

    public static event Action<BanIssuedEventArgs> BanIssued;

    public static event Action<BanRevokingEventArgs> BanRevoking;

    public static event Action<BanRevokedEventArgs> BanRevoked;

    public static void OnWaitingForPlayers() => WaitingForPlayers.InvokeSafely();

    public static void OnRemoteAdminCommandExecuting(RemoteAdminCommandExecutingEventArgs ev) => RemoteAdminCommandExecuting.InvokeSafely(ev);

    public static void OnConsoleCommandExecuting(ConsoleCommandExecutingEventArgs ev) => ConsoleCommandExecuting.InvokeSafely(ev);

    public static void OnBanIssuing(BanIssuingEventArgs ev) => BanIssuing.InvokeSafely(ev);

    public static void OnBanIssued(BanIssuedEventArgs ev) => BanIssued.InvokeSafely(ev);

    public static void OnBanRevoking(BanRevokingEventArgs ev) => BanRevoking.InvokeSafely(ev);

    public static void OnBanRevoked(BanRevokedEventArgs ev) => BanRevoked.InvokeSafely(ev);
}
