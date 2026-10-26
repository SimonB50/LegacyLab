using HarmonyLib;

using MistakenLab.API.Events.EventArgs.Player;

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
public class BannedPatch
{
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7
    public static void Postfix(BanPlayer __instance, GameObject user, int duration, string reason)
    {
        if (user == null)
            return;
        PlayerEvents.OnPlayerBanned(new PlayerBannedEventArgs(Features.Wrappers.Player.Get(user), duration, reason));
    }
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
    public static void Postfix(GameObject user, int duration, string reason, bool __result)
    {
        if (user == null || !__result)
            return;

        PlayerEvents.OnPlayerBanned(new PlayerBannedEventArgs(Features.Wrappers.Player.Get(user), duration, reason));
    }
#elif SERVER_IS_11
    public static void Postfix(GameObject user, long duration, string reason, bool __result)
    {
        if (user == null || !__result)
            return;

        PlayerEvents.OnPlayerBanned(new PlayerBannedEventArgs(Features.Wrappers.Player.Get(user), (int)duration, reason));
    }
#elif SERVER_IS_12
    public static void Postfix(ReferenceHub target, string reason, long duration, bool __result)
    {
        if (target == null || !__result)
            return;

        PlayerEvents.OnPlayerBanned(new PlayerBannedEventArgs(Features.Wrappers.Player.Get(target.gameObject), (int)duration, reason));
    }
#elif SERVER_IS_13
    public static void Postfix(Footprinting.Footprint target, string reason, long duration, bool __result)
    {
        if (target.Hub == null || !__result)
            return;

        PlayerEvents.OnPlayerBanned(new PlayerBannedEventArgs(Features.Wrappers.Player.Get(target.Hub.gameObject), (int)duration, reason));
    }
#endif
}
