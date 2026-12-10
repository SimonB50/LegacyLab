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
#elif SERVER_LE_13
[HarmonyPatch(typeof(global::ReservedSlot), nameof(global::ReservedSlot.HasReservedSlot))]
#else
// v14 dropped the bypass out-parameter of ReservedSlot.HasReservedSlot; the slot-count check moved to the transport.
[HarmonyPatch(typeof(global::CustomLiteNetLib4MirrorTransport), nameof(global::CustomLiteNetLib4MirrorTransport.HasReservedSlot))]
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
#elif SERVER_LE_13
    public static void Postfix(string __0, ref bool __1, ref bool __result)
    {
        __result = Check(__0, null, __result, ref __1);
    }
#else
    public static bool Prefix(string userId, global::CentralAuthPreauthFlags flags, ref bool __result, out string __state)
    {
        __state = null;

        // Staff with the reserved-slot preauth flag always get in; the game decides that on its own.
        if ((flags & global::CentralAuthPreauthFlags.ReservedSlot) != 0 && global::ServerStatic.PermissionsHandler.BanTeamSlots)
            return true;

        if (!global::CustomLiteNetLib4MirrorTransport.UseReservedSlots || string.IsNullOrEmpty(userId))
            return true;

        bool raw = global::ReservedSlot.HasReservedSlot(userId);
        bool bypass = false;
        bool has = Check(userId, null, raw, ref bypass);
        if (!has)
        {
            __result = false;
            return false;
        }

        if (bypass)
        {
            __result = true;
            return false;
        }

        // Granted by a plugin: let the game run its slot-count check as if the user were on the list.
        if (!raw)
        {
            string id = userId.Trim();
            if (global::ReservedSlot.Users.Add(id))
                __state = id;
        }

        return true;
    }

    // A finalizer (not a postfix) so the temporary entry is removed even if the original throws.
    public static void Finalizer(string __state)
    {
        if (__state != null)
            global::ReservedSlot.Users.Remove(__state);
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
