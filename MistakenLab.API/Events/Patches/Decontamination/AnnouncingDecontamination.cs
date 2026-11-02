using System.Reflection;

using HarmonyLib;

#if SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using LightContainmentZoneDecontamination;
#endif
using MistakenLab.API.Events.EventArgs.Decontamination;

namespace MistakenLab.API.Events.Patches.Decontamination;

[HarmonyPatch]
public static class AnnouncingDecontaminationPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        return AccessTools.Method(typeof(global::DecontaminationLCZ), "CallRpcPlayAnnouncement");
#elif SERVER_IS_9
        return AccessTools.Method(typeof(global::DecontaminationLCZ), "RpcPlayAnnouncement");
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        return AccessTools.Method(typeof(DecontaminationController), "UpdateSpeaker");
#endif
    }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
    [HarmonyPrefix]
    public static bool Prefix([HarmonyArgument(0)] int id, [HarmonyArgument(1)] bool global)
    {
        var ev = new DecontaminationAnnouncingEventArgs(id, global);
        DecontaminationEvents.OnAnnouncing(ev);
        return ev.IsAllowed;
    }
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    [HarmonyPrefix]
    public static bool Prefix(DecontaminationController __instance, [HarmonyArgument(0)] bool hard)
    {
        if (__instance == null || !hard || !Mirror.NetworkServer.active)
        {
            return true;
        }

        int phase = __instance._nextPhase;
        bool isGlobal = __instance._curFunction == DecontaminationController.DecontaminationPhase.PhaseFunction.Final
            || __instance._curFunction == DecontaminationController.DecontaminationPhase.PhaseFunction.GloballyAudible;

        var ev = new DecontaminationAnnouncingEventArgs(phase, isGlobal);
        DecontaminationEvents.OnAnnouncing(ev);
        return ev.IsAllowed;
    }
#endif
}
