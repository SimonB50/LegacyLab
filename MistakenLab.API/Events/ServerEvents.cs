using System;

namespace MistakenLab.API.Events;

public class ServerEvents
{
    public static event Action WaitingForPlayers;

    public static void OnWaitingForPlayers() => WaitingForPlayers?.Invoke();
}
