using HarmonyLib;

using MistakenLab.API.Events.EventArgs.Player;

using UnityEngine;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch(typeof(ReferenceHub), nameof(ReferenceHub.OnDestroy))]
#else
[HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.RemovePlayer))]
#endif
public class LeftPatch
{
#if SERVER_IS_12 || SERVER_IS_13
    public static void Prefix(ReferenceHub __instance)
    {
        if (__instance == null)
            return;

        GameObject player = __instance.gameObject;
        var wrapper = Features.Wrappers.Player.Get(player);
        PlayerEvents.OnPlayerLeft(new PlayerLeftEventArgs(wrapper));

        Features.Wrappers.Player.Remove(player);
    }
#else
    public static void Prefix(GameObject player)
    {
        if (player == null)
            return;

        var wrapper = Features.Wrappers.Player.Get(player);
        PlayerEvents.OnPlayerLeft(new PlayerLeftEventArgs(wrapper));

        Features.Wrappers.Player.Remove(player);
    }
#endif
}
