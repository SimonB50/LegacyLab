using HarmonyLib;

using MistakenLab.API.Events.EventArgs.Warhead;

namespace MistakenLab.API.Events.Patches.Warhead;

[HarmonyPatch(typeof(AlphaWarheadController), nameof(AlphaWarheadController.Detonate))]
public static class DetonatingWarheadPatch
{
    public static bool Prefix(AlphaWarheadController __instance)
    {
        if (__instance == null)
        {
            return true;
        }

        var ev = new DetonatingWarheadEventArgs();
        WarheadEvents.OnDetonating(ev);
        return ev.IsAllowed;
    }

    public static void Postfix(AlphaWarheadController __instance)
    {
        if (__instance != null)
        {
            WarheadEvents.OnDetonated(new DetonatedWarheadEventArgs());
        }
    }
}
