using System.Reflection;

using HarmonyLib;

using MistakenLab.API.Events.EventArgs.Round;

namespace MistakenLab.API.Events.Patches.Round;

[HarmonyPatch]
public static class StartingRoundPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
        return AccessTools.Method(typeof(CharacterClassManager), "ForceRoundStart");
    }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
    [HarmonyPrefix]
    public static bool Prefix()
    {
        if (Features.Wrappers.Round.LobbyLock)
        {
            return false;
        }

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
