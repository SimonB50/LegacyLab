using System;

using LegacyLab.API.Events.EventArgs.Server;

namespace LegacyLab.API.Events;

public class ServerEvents
{
    public static event Action WaitingForPlayers;

    public static event Action<RemoteAdminCommandExecutingEventArgs> RemoteAdminCommandExecuting;

    public static event Action<ConsoleCommandExecutingEventArgs> ConsoleCommandExecuting;

    public static void OnWaitingForPlayers() => WaitingForPlayers.InvokeSafely();

    public static void OnRemoteAdminCommandExecuting(RemoteAdminCommandExecutingEventArgs ev) => RemoteAdminCommandExecuting.InvokeSafely(ev);

    public static void OnConsoleCommandExecuting(ConsoleCommandExecutingEventArgs ev) => ConsoleCommandExecuting.InvokeSafely(ev);
}
