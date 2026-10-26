using HarmonyLib;

using MistakenLab.API.Events.EventArgs.Player;

using UnityEngine;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch(typeof(ReferenceHub), nameof(ReferenceHub.Start))]
#else
[HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.AddPlayer))]
#endif
public class JoinedPatch
{
#if SERVER_IS_12 || SERVER_IS_13
    public static void Postfix(ReferenceHub __instance)
    {
        if (__instance == null)
            return;

        PlayerEvents.OnPlayerJoined(new PlayerJoinedEventArgs(Features.Wrappers.Player.Get(__instance.gameObject)));
    }
#else
    public static void Postfix(GameObject player)
    {
        if (player == null)
            return;

        PlayerEvents.OnPlayerJoined(new PlayerJoinedEventArgs(Features.Wrappers.Player.Get(player)));
    }
#endif
}
