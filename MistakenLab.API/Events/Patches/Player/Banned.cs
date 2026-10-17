using HarmonyLib;
using UnityEngine;

using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events.Patches.Player;

[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser))]
public class BannedPatch
{
#if SERVER_IS_8
    public static void Postfix(BanPlayer __instance, GameObject user, int duration, string reason, bool __result)
    {
        if (user == null || !__result)
            return;

        PlayerEvents.OnPlayerBanned(new PlayerBannedEventArgs(Features.Wrappers.Player.Get(user), duration, reason));
    }
#else
    public static void Postfix(BanPlayer __instance, GameObject user, int duration, string reason)
    {
        if (user == null)
        return;
        PlayerEvents.OnPlayerBanned(new PlayerBannedEventArgs(Features.Wrappers.Player.Get(user), duration, reason));
    }
#endif
}
