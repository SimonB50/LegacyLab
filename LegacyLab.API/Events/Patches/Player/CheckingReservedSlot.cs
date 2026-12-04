#if SERVER_GE_7
using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.API.Events.Patches.Player;

/// <summary>
/// Adds <see cref="ReservedSlots.Grant"/> and <see cref="PlayerEvents.PlayerCheckingReservedSlot"/> to the game's
/// reserved slot check: v7-v8 <c>ReservedSlot.ContainsIP(ip)</c> (only called when the server is full), v9-v11
/// <c>HasReservedSlot(userId)</c>, v12+ <c>HasReservedSlot(userId, out bypass)</c>.
/// </summary>
#if SERVER_LE_8
[HarmonyPatch(typeof(global::ReservedSlot), nameof(global::ReservedSlot.ContainsIP))]
#else
[HarmonyPatch(typeof(global::ReservedSlot), nameof(global::ReservedSlot.HasReservedSlot))]
#endif
public static class CheckingReservedSlotPatch
{
#if SERVER_LE_8
    public static void Postfix(string __0, ref bool __result)
    {
        bool bypass = false;
        __result = Check(null, __0, __result, ref bypass);
    }
#elif SERVER_LE_11
    public static void Postfix(string __0, ref bool __result)
    {
        bool bypass = false;
        __result = Check(__0, null, __result, ref bypass);
    }
#else
    public static void Postfix(string __0, ref bool __1, ref bool __result)
    {
        __result = Check(__0, null, __result, ref __1);
    }
#endif

    private static bool Check(string userId, string ip, bool has, ref bool bypass)
    {
        if (!has && ReservedSlots.IsGranted(userId ?? ip))
            has = true;

        var ev = new PlayerCheckingReservedSlotEventArgs(userId, ip, has, bypass);
        PlayerEvents.OnPlayerCheckingReservedSlot(ev);
        bypass = ev.BypassLimit;
        return ev.HasReservedSlot;
    }
}
#endif
