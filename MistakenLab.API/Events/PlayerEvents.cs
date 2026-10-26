using System;

using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events;

public class PlayerEvents
{
    public static event Action<PlayerJoinedEventArgs> PlayerJoined;

    public static event Action<PlayerLeftEventArgs> PlayerLeft;

    public static event Action<PlayerBanningEventArgs> PlayerBanning;

    public static event Action<PlayerBannedEventArgs> PlayerBanned;

    public static void OnPlayerJoined(PlayerJoinedEventArgs ev) => PlayerJoined?.Invoke(ev);

    public static void OnPlayerLeft(PlayerLeftEventArgs ev) => PlayerLeft?.Invoke(ev);

    public static void OnPlayerBanning(PlayerBanningEventArgs ev) => PlayerBanning?.Invoke(ev);

    public static void OnPlayerBanned(PlayerBannedEventArgs ev) => PlayerBanned?.Invoke(ev);
}
