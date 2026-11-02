using System.Reflection;

using HarmonyLib;

using MistakenLab.API.Events.EventArgs.Round;

using RoundWrapper = MistakenLab.API.Features.Wrappers.Round;

namespace MistakenLab.API.Events.Patches.Round;

[HarmonyPatch]
public static class RestartingRoundPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        return AccessTools.Method(typeof(PlayerStats), "Roundrestart");
#else
        return AccessTools.Method(typeof(RoundRestarting.RoundRestart), "ChangeLevel");
#endif
    }

    [HarmonyPrefix]
    public static void Prefix()
    {
        RoundWrapper.OnRestartingRound();
        RoundEvents.OnRestarting(new RestartingRoundEventArgs());
    }
}
