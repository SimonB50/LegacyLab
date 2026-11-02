using System.Reflection;

using HarmonyLib;

using MistakenLab.API.Events.EventArgs.Round;

using RoundWrapper = MistakenLab.API.Features.Wrappers.Round;

namespace MistakenLab.API.Events.Patches.Round;

[HarmonyPatch]
public static class StartedRoundPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        return AccessTools.Method(typeof(CharacterClassManager), "CmdStartRound");
#else
        return AccessTools.Method(typeof(CharacterClassManager), "RpcRoundStarted");
#endif
    }

    [HarmonyPostfix]
    public static void Postfix()
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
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

        RoundWrapper.OnRoundStarted();
        RoundEvents.OnStarted(new RoundStartedEventArgs());
    }
}
