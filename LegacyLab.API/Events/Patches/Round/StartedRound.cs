using System.Reflection;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Round;

using RoundWrapper = LegacyLab.API.Features.Wrappers.Round;

namespace LegacyLab.API.Events.Patches.Round;

[HarmonyPatch]
public static class StartedRoundPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
#if SERVER_LE_9
        return AccessTools.Method(typeof(CharacterClassManager), "CmdStartRound");
#else
        return AccessTools.Method(typeof(CharacterClassManager), "RpcRoundStarted");
#endif
    }

    [HarmonyPostfix]
    public static void Postfix()
    {
#if SERVER_LE_8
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
