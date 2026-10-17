using HarmonyLib;
using UnityEngine;

using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events.Patches.Player;

[HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.RemovePlayer))]
public class LeftPatch
{
    public static void Prefix(GameObject player)
    {
        if (player == null)
            return;

        var wrapper = Features.Wrappers.Player.Get(player);
        PlayerEvents.OnPlayerLeft(new PlayerLeftEventArgs(wrapper));

        Features.Wrappers.Player.Remove(player);
    }
}
