using System;

using HarmonyLib;

using MistakenLab.API.Events.EventArgs.Player;
using MistakenLab.API.Events.Patches.RemoteAdmin;

using UnityEngine;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser))]
#elif SERVER_IS_9 || SERVER_IS_10
[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser), new[] { typeof(GameObject), typeof(int), typeof(string), typeof(string), typeof(bool) })]
#elif SERVER_IS_11
[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser), new[] { typeof(GameObject), typeof(long), typeof(string), typeof(string), typeof(bool) })]
#elif SERVER_IS_12
[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser), new[] { typeof(ReferenceHub), typeof(CommandSystem.ICommandSender), typeof(string), typeof(long) })]
#elif SERVER_IS_13
[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser), new[] { typeof(Footprinting.Footprint), typeof(CommandSystem.ICommandSender), typeof(string), typeof(long) })]
#endif
public class BanningPatch
{
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7
    public static bool Prefix(BanPlayer __instance, GameObject user, int duration, string reason, ref string __result)
    {
        if (user == null || Hooks.IsActive("BAN"))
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
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
    public static bool Prefix(GameObject user, int duration, string reason, string issuer, ref bool __result)
    {
        if (user == null || Hooks.IsActive("BAN"))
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
#elif SERVER_IS_11
    public static bool Prefix(GameObject user, long duration, string reason, string issuer, ref bool __result)
    {
        if (user == null || Hooks.IsActive("BAN"))
            return true;

        var ev = new PlayerBanningEventArgs(Features.Wrappers.Player.Get(user), (int)duration, reason);
        PlayerEvents.OnPlayerBanning(ev);

        if (!ev.IsAllowed)
        {
            __result = false;
            return false;
        }

        return true;
    }
#elif SERVER_IS_12
    public static bool Prefix(ReferenceHub target, string reason, long duration, ref bool __result)
    {
        if (target == null || Hooks.IsActive("BAN"))
            return true;

        var ev = new PlayerBanningEventArgs(Features.Wrappers.Player.Get(target.gameObject), (int)duration, reason);
        PlayerEvents.OnPlayerBanning(ev);

        if (!ev.IsAllowed)
        {
            __result = false;
            return false;
        }

        return true;
    }
#elif SERVER_IS_13
    public static bool Prefix(Footprinting.Footprint target, string reason, long duration, ref bool __result)
    {
        if (target.Hub == null || Hooks.IsActive("BAN"))
            return true;

        var ev = new PlayerBanningEventArgs(Features.Wrappers.Player.Get(target.Hub.gameObject), (int)duration, reason);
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
