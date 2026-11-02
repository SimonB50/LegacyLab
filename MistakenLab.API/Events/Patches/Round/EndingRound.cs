using System.Reflection;

using HarmonyLib;

using MistakenLab.API.Enums;
using MistakenLab.API.Events.EventArgs.Round;

using RoundWrapper = MistakenLab.API.Features.Wrappers.Round;

namespace MistakenLab.API.Events.Patches.Round;

[HarmonyPatch]
public static class EndingRoundPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
#if SERVER_IS_5
        return AccessTools.Method(typeof(RoundSummary), "CallRpcSetSummary");
#elif SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        return AccessTools.Method(typeof(RoundSummary), "CallRpcShowRoundSummary");
#else
        return AccessTools.Method(typeof(RoundSummary), "RpcShowRoundSummary");
#endif
    }

#if SERVER_IS_5
    [HarmonyPrefix]
    public static bool Prefix()
    {
        if (!UnityEngine.Networking.NetworkServer.active)
        {
            return true;
        }

        if (RoundWrapper.RoundLock)
        {
            return false;
        }

        var ev = new RoundEndingEventArgs(LeadingTeam.Draw);
        RoundEvents.OnEnding(ev);

        if (!ev.IsAllowed)
        {
            RoundWrapper.RoundLock = true;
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
    public static bool Prefix(RoundSummary.LeadingTeam leadingTeam)
    {
#if SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        if (!UnityEngine.Networking.NetworkServer.active)
        {
            return true;
        }

        if (RoundWrapper.RoundLock)
        {
            return false;
        }
#else
        if (!Mirror.NetworkServer.active)
        {
            return true;
        }
#endif

        var team = (LeadingTeam)(int)leadingTeam;
        var ev = new RoundEndingEventArgs(team);
        RoundEvents.OnEnding(ev);

        if (!ev.IsAllowed)
        {
            RoundWrapper.RoundLock = true;
            return false;
        }

        return true;
    }

    [HarmonyPostfix]
    public static void Postfix(RoundSummary.LeadingTeam leadingTeam)
    {
#if SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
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

        var team = (LeadingTeam)(int)leadingTeam;
        RoundWrapper.OnRoundEnded();
        RoundEvents.OnEnded(new RoundEndedEventArgs(team, RoundWrapper.Duration));
    }
#endif
}
