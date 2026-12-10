using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.Patches.RemoteAdmin;

using UnityEngine;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Player;

/// <summary>
/// Raises <see cref="PlayerEvents.PlayerBanning"/>, and up to v11 <see cref="PlayerEvents.PlayerKicking"/> for bans of
/// length 0 (the game kicks through <c>BanUser</c> there). From v12 kicks go through <see cref="KickingPatch"/>.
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
public class BanningPatch
{
#if SERVER_LE_6
    public static bool Prefix(GameObject user, int duration, ref string reason, ref string __result)
    {
        if (user == null || Hooks.IsActive("BAN"))
            return true;

        if (!BanFlow.Raise(PlayerWrapper.Get(user), duration, ref reason, null, null, out string response))
        {
            __result = response;
            return false;
        }

        return true;
    }
#elif SERVER_IS_7
    public static bool Prefix(GameObject user, int duration, ref string reason, string issuer, ref string __result)
    {
        if (user == null || Hooks.IsActive("BAN"))
            return true;

        if (!BanFlow.Raise(PlayerWrapper.Get(user), duration, ref reason, null, issuer, out string response))
        {
            __result = response;
            return false;
        }

        return true;
    }
#elif SERVER_GE_8 && SERVER_LE_10
    public static bool Prefix(GameObject user, int duration, ref string reason, string issuer, ref bool __result)
    {
        if (user == null || Hooks.IsActive("BAN"))
            return true;

        if (!BanFlow.Raise(PlayerWrapper.Get(user), duration, ref reason, null, issuer, out _))
        {
            __result = false;
            return false;
        }

        return true;
    }
#elif SERVER_IS_11
    public static bool Prefix(GameObject user, long duration, ref string reason, string issuer, ref bool __result)
    {
        if (user == null || Hooks.IsActive("BAN"))
            return true;

        if (!BanFlow.Raise(PlayerWrapper.Get(user), duration, ref reason, null, issuer, out _))
        {
            __result = false;
            return false;
        }

        return true;
    }
#elif SERVER_IS_12
    public static bool Prefix(ReferenceHub target, CommandSystem.ICommandSender issuer, ref string reason, long duration, ref bool __result)
    {
        // Duration 0 is forwarded to KickUser, which raises the kick events.
        if (target == null || duration == 0 || Hooks.IsActive("BAN"))
            return true;

        if (!BanFlow.Raise(PlayerWrapper.Get(target.gameObject), duration, ref reason, BanFlow.GetIssuer(issuer), issuer?.LogName, out _))
        {
            __result = false;
            return false;
        }

        return true;
    }
#elif SERVER_GE_13
    public static bool Prefix(Footprinting.Footprint target, CommandSystem.ICommandSender issuer, ref string reason, long duration, ref bool __result)
    {
        // Duration 0 is forwarded to KickUser, which raises the kick events. Offline footprints have no player.
        if (target.Hub == null || duration == 0 || Hooks.IsActive("BAN"))
            return true;

        if (!BanFlow.Raise(PlayerWrapper.Get(target.Hub.gameObject), duration, ref reason, BanFlow.GetIssuer(issuer), issuer?.LogName, out _))
        {
            __result = false;
            return false;
        }

        return true;
    }
#endif
}

#if SERVER_GE_12
/// <summary>
/// Raises <see cref="PlayerEvents.PlayerKicking"/> and <see cref="PlayerEvents.PlayerKicked"/> (v12+).
/// </summary>
[HarmonyPatch(typeof(BanPlayer), nameof(BanPlayer.KickUser), new[] { typeof(ReferenceHub), typeof(CommandSystem.ICommandSender), typeof(string) })]
public class KickingPatch
{
    public static bool Prefix(ReferenceHub target, CommandSystem.ICommandSender issuer, ref string reason, ref bool __result, out bool __state)
    {
        __state = false;
        if (target == null)
            return true;

        PlayerWrapper player = PlayerWrapper.Get(target.gameObject);
        if (player == null)
            return true;

        __state = true;
        if (Hooks.IsActive("BAN"))
            return true;

        var ev = new PlayerKickingEventArgs(player, reason, BanFlow.GetIssuer(issuer), issuer?.LogName);
        PlayerEvents.OnPlayerKicking(ev);
        if (!ev.IsAllowed)
        {
            __state = false;
            __result = false;
            return false;
        }

        reason = ev.Reason ?? string.Empty;
        return true;
    }

    public static void Postfix(ReferenceHub target, CommandSystem.ICommandSender issuer, string reason, bool __result, bool __state)
    {
        if (!__state || !__result)
            return;

        PlayerWrapper player = PlayerWrapper.Get(target.gameObject);
        if (player != null)
            PlayerEvents.OnPlayerKicked(new PlayerKickedEventArgs(player, reason, BanFlow.GetIssuer(issuer), issuer?.LogName));
    }
}
#endif

/// <summary>
/// Shared ban/kick event raising for the <c>BanPlayer</c> patches.
/// </summary>
internal static class BanFlow
{
    /// <summary>
    /// Raises <c>PlayerKicking</c> (duration 0 or less) or <c>PlayerBanning</c>.
    /// </summary>
    /// <returns><see langword="false"/> if a handler cancelled.</returns>
    internal static bool Raise(PlayerWrapper player, long duration, ref string reason, PlayerWrapper issuer, string issuerName, out string response)
    {
        response = null;
        if (player == null)
            return true;

        if (duration <= 0)
        {
            var kick = new PlayerKickingEventArgs(player, reason, issuer, issuerName);
            PlayerEvents.OnPlayerKicking(kick);
            if (!kick.IsAllowed)
            {
                response = "Action cancelled by plugin.";
                return false;
            }

            reason = kick.Reason ?? string.Empty;
            return true;
        }

        var ban = new PlayerBanningEventArgs(player, duration, reason, issuer, issuerName);
        PlayerEvents.OnPlayerBanning(ban);
        if (!ban.IsAllowed)
        {
            response = ban.Response ?? "Action cancelled by plugin.";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Raises <c>PlayerKicked</c> (duration 0 or less) or <c>PlayerBanned</c>.
    /// </summary>
    internal static void RaiseAfter(PlayerWrapper player, long duration, string reason, PlayerWrapper issuer, string issuerName)
    {
        if (player == null)
            return;

        if (duration <= 0)
            PlayerEvents.OnPlayerKicked(new PlayerKickedEventArgs(player, reason, issuer, issuerName));
        else
            PlayerEvents.OnPlayerBanned(new PlayerBannedEventArgs(player, duration, reason, issuer, issuerName));
    }

#if SERVER_GE_12
    internal static PlayerWrapper GetIssuer(CommandSystem.ICommandSender issuer) =>
        issuer is CommandSender sender ? Hooks.GetPlayer(sender) : null;
#endif
}
