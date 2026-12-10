using HarmonyLib;

using UnityEngine;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Player;

/// <summary>
/// Raises <see cref="PlayerEvents.PlayerBanned"/>, and up to v11 <see cref="PlayerEvents.PlayerKicked"/> for bans of
/// length 0.
/// </summary>
#if SERVER_LE_8
[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser))]
#elif SERVER_GE_9 && SERVER_LE_10
[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser), new[] { typeof(GameObject), typeof(int), typeof(string), typeof(string), typeof(bool) })]
#elif SERVER_IS_11
[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser), new[] { typeof(GameObject), typeof(long), typeof(string), typeof(string), typeof(bool) })]
#elif SERVER_IS_12
[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser), new[] { typeof(ReferenceHub), typeof(CommandSystem.ICommandSender), typeof(string), typeof(long) })]
#elif SERVER_GE_13
[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.BanUser), new[] { typeof(Footprinting.Footprint), typeof(CommandSystem.ICommandSender), typeof(string), typeof(long) })]
#endif
public class BannedPatch
{
    // The player object is resolved before the original runs: it disconnects the player.
#if SERVER_LE_6
    public static void Prefix(GameObject user, out PlayerWrapper __state) => __state = user != null ? PlayerWrapper.Get(user) : null;

    public static void Postfix(int duration, string reason, string __result, PlayerWrapper __state)
    {
        if (__result == "good")
            BanFlow.RaiseAfter(__state, duration, reason, null, null);
    }
#elif SERVER_IS_7
    public static void Prefix(GameObject user, out PlayerWrapper __state) => __state = user != null ? PlayerWrapper.Get(user) : null;

    public static void Postfix(int duration, string reason, string issuer, string __result, PlayerWrapper __state)
    {
        if (__result == "good")
            BanFlow.RaiseAfter(__state, duration, reason, null, issuer);
    }
#elif SERVER_GE_8 && SERVER_LE_10
    public static void Prefix(GameObject user, out PlayerWrapper __state) => __state = user != null ? PlayerWrapper.Get(user) : null;

    public static void Postfix(int duration, string reason, string issuer, bool __result, PlayerWrapper __state)
    {
        if (__result)
            BanFlow.RaiseAfter(__state, duration, reason, null, issuer);
    }
#elif SERVER_IS_11
    public static void Prefix(GameObject user, out PlayerWrapper __state) => __state = user != null ? PlayerWrapper.Get(user) : null;

    public static void Postfix(long duration, string reason, string issuer, bool __result, PlayerWrapper __state)
    {
        if (__result)
            BanFlow.RaiseAfter(__state, duration, reason, null, issuer);
    }
#elif SERVER_IS_12
    public static void Prefix(ReferenceHub target, out PlayerWrapper __state) => __state = target != null ? PlayerWrapper.Get(target.gameObject) : null;

    public static void Postfix(CommandSystem.ICommandSender issuer, string reason, long duration, bool __result, PlayerWrapper __state)
    {
        // Duration 0 is forwarded to KickUser, which raises PlayerKicked.
        if (__result && duration != 0)
            BanFlow.RaiseAfter(__state, duration, reason, BanFlow.GetIssuer(issuer), issuer?.LogName);
    }
#elif SERVER_GE_13
    public static void Prefix(Footprinting.Footprint target, out PlayerWrapper __state) => __state = target.Hub != null ? PlayerWrapper.Get(target.Hub.gameObject) : null;

    public static void Postfix(CommandSystem.ICommandSender issuer, string reason, long duration, bool __result, PlayerWrapper __state)
    {
        // Duration 0 is forwarded to KickUser, which raises PlayerKicked.
        if (__result && duration != 0)
            BanFlow.RaiseAfter(__state, duration, reason, BanFlow.GetIssuer(issuer), issuer?.LogName);
    }
#endif
}
