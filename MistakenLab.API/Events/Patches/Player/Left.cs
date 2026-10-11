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

        PlayerEvents.OnPlayerLeft(new PlayerLeftEventArgs(Features.Wrappers.Player.Get(player)));
    }
}
