using System.Reflection;

using HarmonyLib;

#if SERVER_GE_10
using LightContainmentZoneDecontamination;
#endif
using LegacyLab.API.Events.EventArgs.Decontamination;

namespace LegacyLab.API.Events.Patches.Decontamination;

[HarmonyPatch]
public static class AnnouncingDecontaminationPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
#if SERVER_LE_8
        return AccessTools.Method(typeof(global::DecontaminationLCZ), "CallRpcPlayAnnouncement");
#elif SERVER_IS_9
        return AccessTools.Method(typeof(global::DecontaminationLCZ), "RpcPlayAnnouncement");
#elif SERVER_GE_10
        return AccessTools.Method(typeof(DecontaminationController), "UpdateSpeaker");
#endif
    }

#if SERVER_LE_9
    [HarmonyPrefix]
    public static bool Prefix([HarmonyArgument(0)] int id, [HarmonyArgument(1)] bool global)
    {
        var ev = new DecontaminationAnnouncingEventArgs(id, global);
        DecontaminationEvents.OnAnnouncing(ev);
        return ev.IsAllowed;
    }
#elif SERVER_GE_10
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
