#if SERVER_IS_5
using System.Collections;
#elif SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
using System.Collections.Generic;
#endif
using System.Reflection;

using HarmonyLib;

using MistakenLab.API.Events.EventArgs.Decontamination;

using DecontaminationWrapper = MistakenLab.API.Features.Wrappers.Decontamination;

namespace MistakenLab.API.Events.Patches.Decontamination;

[HarmonyPatch]
public static class DecontaminatingPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
#if SERVER_IS_5
        return AccessTools.Method(typeof(global::DecontaminationLCZ), "KillPlayersInLCZ");
#elif SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        return AccessTools.Method(typeof(global::DecontaminationLCZ), "_KillPlayersInLCZ");
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        return AccessTools.Method(typeof(LightContainmentZoneDecontamination.DecontaminationController), "FinishDecontamination");
#endif
    }

#if SERVER_IS_5
    [HarmonyPrefix]
    public static bool Prefix(ref IEnumerator __result, out bool __state)
    {
        var ev = new DecontaminatingEventArgs();
        DecontaminationEvents.OnDecontaminating(ev);

        if (!ev.IsAllowed)
        {
            __state = false;
            __result = EmptyCoroutine();
            return false;
        }

        __state = true;
        DecontaminationWrapper.IsDecontaminatingInternal = true;
        return true;
    }

    private static IEnumerator EmptyCoroutine()
    {
        yield break;
    }
#elif SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
    [HarmonyPrefix]
    public static bool Prefix(ref IEnumerator<float> __result, out bool __state)
    {
        var ev = new DecontaminatingEventArgs();
        DecontaminationEvents.OnDecontaminating(ev);

        if (!ev.IsAllowed)
        {
            __state = false;
            __result = EmptyCoroutine();
            return false;
        }

        __state = true;
        DecontaminationWrapper.IsDecontaminatingInternal = true;
        return true;
    }

    private static IEnumerator<float> EmptyCoroutine()
    {
        yield break;
    }
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    [HarmonyPrefix]
    public static bool Prefix(out bool __state)
    {
        if (!Mirror.NetworkServer.active)
        {
            __state = false;
            return true;
        }

        var ev = new DecontaminatingEventArgs();
        DecontaminationEvents.OnDecontaminating(ev);

        if (!ev.IsAllowed)
        {
            __state = false;
            return false;
        }

        __state = true;
        DecontaminationWrapper.IsDecontaminatingInternal = true;
        return true;
    }
#endif

    [HarmonyPostfix]
    public static void Postfix(bool __state)
    {
        if (__state)
        {
            DecontaminationEvents.OnDecontaminated(new DecontaminatedEventArgs());
        }
    }
}
