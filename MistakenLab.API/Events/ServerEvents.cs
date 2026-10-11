using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MistakenLab.API.Events;

public class ServerEvents
{
    public static event Action WaitingForPlayers;

    public static void OnWaitingForPlayers() => WaitingForPlayers?.Invoke();
}
