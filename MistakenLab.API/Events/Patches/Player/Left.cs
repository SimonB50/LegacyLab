using HarmonyLib;
using UnityEngine;

using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events.Patches.Player;

[HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.RemovePlayer))]
public class LeftPatch
{
    public static void Prefix(PlayerManager __instance, GameObject player)
    {
        if (player == null)
            return;

        var wrapper = Features.Wrappers.Player.Get(player);
        PlayerEvents.OnPlayerLeft(new PlayerLeftEventArgs(wrapper));

        // Simon dał tutaj memory leak bo nigdy nie usuwał gracza z cache
        Features.Wrappers.Player.Remove(player);
    }
}
