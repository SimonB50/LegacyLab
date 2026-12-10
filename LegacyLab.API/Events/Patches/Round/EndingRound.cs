using System.Reflection;

using HarmonyLib;

using LegacyLab.API.Enums;
using LegacyLab.API.Events.EventArgs.Round;

using RoundWrapper = LegacyLab.API.Features.Wrappers.Round;

namespace LegacyLab.API.Events.Patches.Round;

[HarmonyPatch]
public static class EndingRoundPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
#if SERVER_IS_5
        return AccessTools.Method(typeof(RoundSummary), "CallRpcSetSummary");
#elif SERVER_GE_6 && SERVER_LE_8
        return AccessTools.Method(typeof(RoundSummary), "CallRpcShowRoundSummary");
#else
        return AccessTools.Method(typeof(RoundSummary), "RpcShowRoundSummary");
#endif
    }

#if SERVER_IS_5
    [HarmonyPrefix]
    public static bool Prefix(RoundSummary __instance)
    {
        if (!UnityEngine.Networking.NetworkServer.active)
        {
            return true;
        }

        if (RoundWrapper.RoundLock)
        {
            __instance.roundHasEnded = false;
            return false;
        }

        var ev = new RoundEndingEventArgs(LeadingTeam.Draw);
        RoundEvents.OnEnding(ev);

        if (!ev.IsAllowed)
        {
            RoundWrapper.RoundLock = true;
            __instance.roundHasEnded = false;
            return false;
        }

        return true;
    }

    [HarmonyPostfix]
    public static void Postfix()
    {
        if (!UnityEngine.Networking.NetworkServer.active)
        {
            return;
        }

        RoundWrapper.OnRoundEnded();
        RoundEvents.OnEnded(new RoundEndedEventArgs(LeadingTeam.Draw, RoundWrapper.Duration));
    }
#else
    [HarmonyPrefix]
    public static bool Prefix(RoundSummary __instance, RoundSummary.LeadingTeam leadingTeam)
    {
#if SERVER_GE_6 && SERVER_LE_8
        if (!UnityEngine.Networking.NetworkServer.active)
        {
            return true;
        }

        if (RoundWrapper.RoundLock)
        {
            __instance.roundEnded = false;
            return false;
        }
#else
        if (!Mirror.NetworkServer.active)
        {
            return true;
        }
#endif

        var team = ToLeadingTeam(leadingTeam);
        var ev = new RoundEndingEventArgs(team);
        RoundEvents.OnEnding(ev);

        if (!ev.IsAllowed)
        {
            RoundWrapper.RoundLock = true;
#if SERVER_GE_6 && SERVER_LE_9
            __instance.roundEnded = false;
#elif SERVER_IS_11
            __instance.RoundEnded = false;
#elif SERVER_IS_10 || (SERVER_GE_12 && SERVER_LE_13)
            __instance._roundEnded = false;
#elif SERVER_GE_14
            __instance.IsRoundEnded = false;
#endif
            return false;
        }

        return true;
    }

    [HarmonyPostfix]
    public static void Postfix(RoundSummary.LeadingTeam leadingTeam)
    {
#if SERVER_GE_6 && SERVER_LE_8
        if (!UnityEngine.Networking.NetworkServer.active)
        {
            return;
        }
#else
        if (!Mirror.NetworkServer.active)
        {
            return;
        }
#endif

        var team = ToLeadingTeam(leadingTeam);
        RoundWrapper.OnRoundEnded();
        RoundEvents.OnEnded(new RoundEndedEventArgs(team, RoundWrapper.Duration));
    }

    private static LeadingTeam ToLeadingTeam(RoundSummary.LeadingTeam leadingTeam)
    {
#if SERVER_GE_14
        // v14 inserted Flamingos before Draw, so the values no longer line up.
        return leadingTeam switch
        {
            RoundSummary.LeadingTeam.FacilityForces => LeadingTeam.FacilityForces,
            RoundSummary.LeadingTeam.ChaosInsurgency => LeadingTeam.ChaosInsurgency,
            RoundSummary.LeadingTeam.Anomalies => LeadingTeam.Anomalies,
            RoundSummary.LeadingTeam.Flamingos => LeadingTeam.Flamingos,
            _ => LeadingTeam.Draw,
        };
#else
        return (LeadingTeam)(int)leadingTeam;
#endif
    }
#endif
}

#if SERVER_IS_5
[HarmonyPatch(typeof(RoundSummary), nameof(RoundSummary.CheckForEnding))]
public static class RoundLockCheckForEndingPatch
{
    [HarmonyPrefix]
    public static bool Prefix()
    {
        return !RoundWrapper.RoundLock;
    }

    [HarmonyPostfix]
    public static void Postfix(RoundSummary __instance)
    {
        if (RoundWrapper.RoundLock)
        {
            __instance.roundHasEnded = false;
            __instance.CancelInvoke("RoundRestart");
        }
    }
}

[HarmonyPatch(typeof(RoundSummary), "RoundRestart")]
public static class RoundLockRestartPatch
{
    [HarmonyPrefix]
    public static bool Prefix()
    {
        return !RoundWrapper.RoundLock;
    }
}
#elif SERVER_GE_6 && SERVER_LE_8
[HarmonyPatch(typeof(RoundSummary), "RoundInProgress")]
public static class RoundLockInProgressPatch
{
    [HarmonyPrefix]
    public static bool Prefix(ref bool __result)
    {
        if (RoundWrapper.RoundLock)
        {
            __result = false;
            return false;
        }

        return true;
    }
}
#endif
