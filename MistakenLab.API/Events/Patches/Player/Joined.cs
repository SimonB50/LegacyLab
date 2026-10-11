using HarmonyLib;
using UnityEngine;

using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events.Patches.Player;

[HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.AddPlayer))]
public class JoinedPatch
{
    public static void Postfix(PlayerManager __instance, GameObject player)
    {
        if (player == null)
            return;

        PlayerEvents.OnPlayerJoined(new PlayerJoinedEventArgs(Features.Wrappers.Player.Get(player)));
    }
}
