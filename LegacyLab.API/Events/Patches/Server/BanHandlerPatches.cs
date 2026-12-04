using System;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Server;
using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.API.Events.Patches.Server;

/// <summary>
/// Tracks nested <c>BanHandler</c> calls so that events fire once per outside call: <c>IssueBan</c> replaces an
/// existing ban by calling <c>RemoveBan</c> and itself, and expired bans are dropped through <c>CheckExpiration</c>.
/// </summary>
internal static class BanGuard
{
    [ThreadStatic]
    private static int _issuing;

    [ThreadStatic]
    private static int _revoking;

    [ThreadStatic]
    private static int _expiring;

    internal static bool Quiet => _issuing > 0 || _revoking > 0 || _expiring > 0;

    internal static bool EnterIssue()
    {
        bool outermost = !Quiet;
        _issuing++;
        return outermost;
    }

    internal static void ExitIssue() => _issuing--;

    internal static bool EnterRevoke()
    {
        bool outermost = !Quiet;
        _revoking++;
        return outermost;
    }

    internal static void ExitRevoke() => _revoking--;

    internal static void EnterExpiry() => _expiring++;

    internal static void ExitExpiry() => _expiring--;
}

/// <summary>
/// Raises <see cref="ServerEvents.BanIssuing"/> and <see cref="ServerEvents.BanIssued"/>.
/// </summary>
[HarmonyPatch(typeof(BanHandler), nameof(BanHandler.IssueBan))]
public static class IssuingBanPatch
{
#if SERVER_LE_7
    public static bool Prefix(BanDetails __0, int __1, ref string __result, out bool __state)
#else
    public static bool Prefix(BanDetails __0, BanHandler.BanType __1, ref bool __result, out bool __state)
#endif
    {
        __state = BanGuard.EnterIssue() && __0 != null && !string.IsNullOrEmpty(__0.Id);
        if (!__state)
            return true;

        var ev = new BanIssuingEventArgs(__0, Bans.KindOf(__1));
        ServerEvents.OnBanIssuing(ev);
        if (ev.IsAllowed)
            return true;

        __state = false;
#if SERVER_LE_7
        __result = "Cancelled by plugin";
#else
        __result = false;
#endif
        return false;
    }

#if SERVER_LE_7
    public static void Postfix(BanDetails __0, int __1, string __result, bool __state)
    {
        if (__state && __result == "good")
            ServerEvents.OnBanIssued(new BanIssuedEventArgs(new BanEntry(__0, Bans.KindOf(__1))));
    }
#else
    public static void Postfix(BanDetails __0, BanHandler.BanType __1, bool __result, bool __state)
    {
        if (__state && __result)
            ServerEvents.OnBanIssued(new BanIssuedEventArgs(new BanEntry(__0, Bans.KindOf(__1))));
    }
#endif

    public static void Finalizer() => BanGuard.ExitIssue();
}

/// <summary>
/// Raises <see cref="ServerEvents.BanRevoking"/> and <see cref="ServerEvents.BanRevoked"/>.
/// </summary>
[HarmonyPatch(typeof(BanHandler), nameof(BanHandler.RemoveBan))]
public static class RevokingBanPatch
{
#if SERVER_LE_7
    public static bool Prefix(string __0, int __1, out bool __state)
#else
    public static bool Prefix(string __0, BanHandler.BanType __1, out bool __state)
#endif
    {
        __state = BanGuard.EnterRevoke() && !string.IsNullOrEmpty(__0);
        if (!__state)
            return true;

        BanKind kind = Bans.KindOf(__1);
        var ev = new BanRevokingEventArgs(__0, kind);
        ServerEvents.OnBanRevoking(ev);
        if (!ev.IsAllowed)
        {
            __state = false;
            return false;
        }

        // Only report bans that existed; the unban command calls RemoveBan for unknown ids too.
        __state = Bans.GetBan(__0, kind) != null;
        return true;
    }

#if SERVER_LE_7
    public static void Postfix(string __0, int __1, bool __state)
#else
    public static void Postfix(string __0, BanHandler.BanType __1, bool __state)
#endif
    {
        if (!__state)
            return;

        BanKind kind = Bans.KindOf(__1);
        if (Bans.GetBan(__0, kind) == null)
            ServerEvents.OnBanRevoked(new BanRevokedEventArgs(__0, kind));
    }

    public static void Finalizer() => BanGuard.ExitRevoke();
}

/// <summary>
/// Keeps the game's removal of expired bans from raising <see cref="ServerEvents.BanRevoking"/>.
/// </summary>
[HarmonyPatch(typeof(BanHandler), nameof(BanHandler.CheckExpiration))]
public static class ExpiringBanPatch
{
    public static void Prefix() => BanGuard.EnterExpiry();

    public static void Finalizer() => BanGuard.ExitExpiry();
}
