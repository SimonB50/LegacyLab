using System;

using HarmonyLib;
using UnityEngine;

using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser))]
#elif SERVER_IS_9 || SERVER_IS_10
[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser), new Type[] {
    typeof(GameObject),
    typeof(int),
    typeof(string),
    typeof(string),
    typeof(bool)
})]
#elif SERVER_IS_11
[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser), new Type[] {
    typeof(GameObject),
    typeof(long),
    typeof(string),
    typeof(string),
    typeof(bool)
})]
#endif
public class BannedPatch
{
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7
    public static void Postfix(BanPlayer __instance, GameObject user, int duration, string reason)
    {
        if (user == null)
            return;
        PlayerEvents.OnPlayerBanned(new PlayerBannedEventArgs(Features.Wrappers.Player.Get(user), duration, reason));
    }
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
    public static void Postfix(BanPlayer __instance, GameObject user, int duration, string reason, bool __result)
    {
        if (user == null || !__result)
            return;

        PlayerEvents.OnPlayerBanned(new PlayerBannedEventArgs(Features.Wrappers.Player.Get(user), duration, reason));
    }
#elif SERVER_IS_11
    public static void Postfix(BanPlayer __instance, GameObject user, long duration, string reason, bool __result)
    {
        if (user == null || !__result)
            return;

        PlayerEvents.OnPlayerBanned(new PlayerBannedEventArgs(Features.Wrappers.Player.Get(user), (int)duration, reason));
    }
#endif
}
