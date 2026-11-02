#if SERVER_IS_5 || SERVER_IS_6
using HarmonyLib;

using UnityEngine;

using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.Patches.Player;

[HarmonyPatch(typeof(global::PlayerStats), nameof(global::PlayerStats.HurtPlayer))]
public static class GodModeHurtPlayerPatch
{
    public static bool Prefix([HarmonyArgument(1)] GameObject go)
    {
        if (go == null)
        {
            return true;
        }

        PlayerWrapper target = PlayerWrapper.Get(go);
        return target == null || !target.IsGodModeEnabled;
    }
}
#endif
