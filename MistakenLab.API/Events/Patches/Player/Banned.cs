using HarmonyLib;
using UnityEngine;

using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events.Patches.Player;

[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser))]
public class BannedPatch
{
    public static void Postfix(BanPlayer __instance, GameObject user, int duration, string reason)
    {
        if (user == null)
            return;

        PlayerEvents.OnPlayerBanned(new PlayerBannedEventArgs(Features.Wrappers.Player.Get(user), duration, reason));
    }
}
