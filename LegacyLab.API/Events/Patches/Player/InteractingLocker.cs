using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Player;

using UnityEngine;

#if SERVER_GE_11
using MapGeneration.Distributors;
#endif

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Player;

internal static class InteractingLockerEvents
{
    /// <returns>Whether the interaction may proceed.</returns>
    internal static bool Raise(PlayerWrapper player, int chamber, Vector3 position)
    {
        if (player == null)
            return true;

        var ev = new PlayerInteractingLockerEventArgs(player, chamber, position);
        PlayerEvents.OnInteractingLocker(ev);
        return ev.IsAllowed;
    }
}

#if SERVER_LE_8
// v5-v8: lockers are used through Searching.CmdPickupItem with the locker as target (v5-v7 take its single item, v8
// opens it). The game's own checks are replayed so only real interactions are reported.
[HarmonyPatch(typeof(Searching), "CmdPickupItem")]
public static class InteractingLockerPatch
{
    public static bool Prefix(Searching __instance, GameObject t)
    {
        if (t == null || __instance == null)
            return true;

        Locker locker = t.GetComponent<Locker>();
#if SERVER_LE_7
        if (locker == null || locker.isTaken)
#else
        if (locker == null || locker.isOpen)
#endif
            return true;

        if (!__instance.ccm.IsHuman() || Vector3.Distance(__instance.GetComponent<PlyMovementSync>().position, t.transform.position) > 3.5f)
            return true;

        return InteractingLockerEvents.Raise(PlayerWrapper.Get(__instance.gameObject), -1, t.transform.position);
    }
}
#elif SERVER_LE_10
// v9-v10: PlayerInteract.CmdUseLocker toggles a chamber of LockerManager.singleton.lockers[lockerId].
[HarmonyPatch(typeof(PlayerInteract), nameof(PlayerInteract.CallCmdUseLocker))]
public static class InteractingLockerPatch
{
#if SERVER_IS_9
    public static bool Prefix(PlayerInteract __instance, int lockerId, int chamberNumber)
#else
    public static bool Prefix(PlayerInteract __instance, byte lockerId, byte chamberNumber)
#endif
    {
        // v9 sends ints, v10 bytes: compare as int so negative v9 values are rejected like the game does.
        int lockerIndex = lockerId;
        int chamber = chamberNumber;
        LockerManager manager = LockerManager.singleton;
        if (__instance == null || manager == null || lockerIndex < 0 || lockerIndex >= manager.lockers.Length)
            return true;

        // (The game also skips chambers without a door animator; that type is not referenced here, and such chambers
        // are not standard lockers anyway.)
        Locker locker = manager.lockers[lockerIndex];
        if (!locker.supportsStandarizedAnimation || chamber < 0 || chamber >= locker.chambers.Length
            || !locker.chambers[chamber].CooldownAtZero())
        {
            return true;
        }

        return InteractingLockerEvents.Raise(PlayerWrapper.Get(__instance.gameObject), chamber, locker.gameObject.position);
    }
}
#else
// v11+: Locker.ServerInteract(ply, colliderId) toggles chamber colliderId (after a permission check).
[HarmonyPatch(typeof(Locker), nameof(Locker.ServerInteract))]
public static class InteractingLockerPatch
{
    public static bool Prefix(Locker __instance, ReferenceHub ply, byte colliderId)
    {
        if (__instance == null || colliderId >= __instance.Chambers.Length || !__instance.Chambers[colliderId].CanInteract)
            return true;

        return InteractingLockerEvents.Raise(PlayerWrapper.Get(ply), colliderId, __instance.transform.position);
    }
}
#endif
