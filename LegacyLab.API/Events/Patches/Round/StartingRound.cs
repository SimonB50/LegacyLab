using System.Reflection;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Round;

namespace LegacyLab.API.Events.Patches.Round;

[HarmonyPatch]
public static class StartingRoundPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
        return AccessTools.Method(typeof(CharacterClassManager), "ForceRoundStart");
    }

#if SERVER_LE_8
    [HarmonyPrefix]
    public static bool Prefix()
    {
        var ev = new RoundStartingEventArgs();
        RoundEvents.OnStarting(ev);
        return ev.IsAllowed;
    }
#else
    [HarmonyPrefix]
    public static bool Prefix(ref bool __result)
    {
        var ev = new RoundStartingEventArgs();
        RoundEvents.OnStarting(ev);

        if (!ev.IsAllowed)
        {
            __result = false;
            return false;
        }

        return true;
    }
#endif
}
