using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;
using UnityEngine;

using MistakenLab.API.Events.EventArgs.Player;
using MistakenLab.API.Features;

using RemoteAdmin;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7
[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser))]
public class BanningPatch
{
    public static bool Prefix(BanPlayer __instance, GameObject user, int duration, string reason, ref string __result)
    {
        if (user == null)
            return true;

        var ev = new PlayerBanningEventArgs(Features.Wrappers.Player.Get(user), duration, reason);
        PlayerEvents.OnPlayerBanning(ev);

        if (!ev.IsAllowed)
        {
            __result = "Action cancelled by plugin.";
            return false;
        }

        return true;
    }
}
#endif
