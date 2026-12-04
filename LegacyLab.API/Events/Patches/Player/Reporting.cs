#if SERVER_GE_8
using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Player;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Player;

/// <summary>
/// Raises <see cref="PlayerEvents.PlayerReporting"/> (v8+) at the start of the server side of <c>CmdReport</c>:
/// v8 <c>CmdReport</c> (UNET), v9-v10 <c>CallCmdReport</c>, v11-v12 <c>UserCode_CmdReport</c>, v13
/// <c>UserCode_CmdReport__UInt32__String__Byte[]__Boolean</c>. The target is a player id up to v11 and a net id from v12.
/// </summary>
#if SERVER_IS_8
[HarmonyPatch(typeof(CheaterReport), nameof(CheaterReport.CmdReport))]
#elif SERVER_GE_9 && SERVER_LE_10
[HarmonyPatch(typeof(CheaterReport), nameof(CheaterReport.CallCmdReport))]
#elif SERVER_GE_11 && SERVER_LE_12
[HarmonyPatch(typeof(CheaterReport), nameof(CheaterReport.UserCode_CmdReport))]
#else
[HarmonyPatch(typeof(CheaterReport), "UserCode_CmdReport__UInt32__String__Byte[]__Boolean")]
#endif
public static class ReportingPatch
{
#if SERVER_LE_9
    public static bool Prefix(CheaterReport __instance, int __0, ref string __1) => Raise(__instance, PlayerWrapper.Get(__0), ref __1, true);
#elif SERVER_GE_10 && SERVER_LE_11
    public static bool Prefix(CheaterReport __instance, int __0, ref string __1, bool __3) => Raise(__instance, PlayerWrapper.Get(__0), ref __1, __3);
#else
    public static bool Prefix(CheaterReport __instance, uint __0, ref string __1, bool __3) =>
        Raise(__instance, ReferenceHub.TryGetHubNetID(__0, out ReferenceHub hub) ? PlayerWrapper.Get(hub) : null, ref __1, __3);
#endif

    private static bool Raise(CheaterReport instance, PlayerWrapper target, ref string reason, bool cheater)
    {
        PlayerWrapper reporter = instance != null ? PlayerWrapper.Get(instance.gameObject) : null;
        if (reporter == null || target == null || reason == null)
            return true;

        var ev = new PlayerReportingEventArgs(reporter, target, reason, cheater);
        PlayerEvents.OnPlayerReporting(ev);
        if (ev.IsAllowed)
        {
            reason = ev.Reason ?? string.Empty;
            return true;
        }

        if (!string.IsNullOrEmpty(ev.Response))
            reporter.SendConsoleMessage(ev.Response, "green");

        return false;
    }
}
#endif
