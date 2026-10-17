using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;
using UnityEngine;

using MistakenLab.API.Events.EventArgs.Player;
using MistakenLab.API.Events.Patches.RemoteAdmin;
using MistakenLab.API.Features;

using RemoteAdmin;

namespace MistakenLab.API.Events.Patches.Player;

[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser))]
public class BanningPatch
{
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7
    public static bool Prefix(BanPlayer __instance, GameObject user, int duration, string reason, ref string __result)
    {
        if (user == null)
            return true;

        var ev = new PlayerBanningEventArgs(Features.Wrappers.Player.Get(user), duration, reason);
        PlayerEvents.OnPlayerBanning(ev);

        if (!ev.IsAllowed)
        {
            __result = ev.Response ?? "Action cancelled by plugin.";
            return false;
        }

        return true;
    }
#elif SERVER_IS_8
    public static bool Prefix(BanPlayer __instance, GameObject user, int duration, string reason, string issuer, ref bool __result)
    {
        if (user == null || RemoteAdminHooks.IsActive("BAN"))
            return true;

        var ev = new PlayerBanningEventArgs(Features.Wrappers.Player.Get(user), duration, reason);
        PlayerEvents.OnPlayerBanning(ev);

        if (!ev.IsAllowed)
        {
            __result = false;
            return false;
        }

        return true;
    }
#endif
}
