using System.Reflection;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Round;

using RoundWrapper = LegacyLab.API.Features.Wrappers.Round;

namespace LegacyLab.API.Events.Patches.Round;

[HarmonyPatch]
public static class RestartingRoundPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
#if SERVER_LE_10
        return AccessTools.Method(typeof(PlayerStats), "Roundrestart");
#else
        return AccessTools.Method(typeof(RoundRestarting.RoundRestart), "ChangeLevel");
#endif
    }

    [HarmonyPrefix]
    public static void Prefix()
    {
        RoundWrapper.OnRestartingRound();

        // Before the event, so tasks scheduled by Restarting handlers survive the restart.
        Features.Timing.OnRoundRestart();
        RoundEvents.OnRestarting(new RestartingRoundEventArgs());
    }
}
