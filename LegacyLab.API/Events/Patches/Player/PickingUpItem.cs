using HarmonyLib;

#if SERVER_GE_11
using InventorySystem.Searching;
#endif

using LegacyLab.API.Events.EventArgs.Player;

#if SERVER_IS_10
using Searching;
#endif

#if SERVER_LE_9
using UnityEngine;
#endif

namespace LegacyLab.API.Events.Patches.Player;

#if SERVER_LE_8
[HarmonyPatch(typeof(Searching), "CmdPickupItem")]
#elif SERVER_IS_9
[HarmonyPatch(typeof(Searching), nameof(Searching.CallCmdPickupItem))]
#elif SERVER_GE_10
[HarmonyPatch(typeof(SearchCoordinator), "ReceiveRequestUnsafe")]
#endif
public class PickingUpItemPatch
{
#if SERVER_LE_8
    public static bool Prefix(Searching __instance, GameObject t)
    {
        if (__instance == null || t == null)
            return true;

        var pickupComponent = t.GetComponent<global::Pickup>();
        if (pickupComponent == null)
            return true;

#if SERVER_IS_8
        if (!__instance._pickupInProgressServer || t != __instance._pickupObjectServer || __instance._pickupProgressServer > 0.25f)
            return true;
#endif

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var pickup = Features.Wrappers.Pickup.Get(pickupComponent);
        var ev = new PlayerPickingUpItemEventArgs(player, pickup);
        PlayerEvents.OnPlayerPickingUpItem(ev);

        return ev.IsAllowed;
    }
#elif SERVER_IS_9
    public static bool Prefix(Searching __instance, GameObject t)
    {
        if (__instance == null || t == null)
            return true;

        var pickupComponent = t.GetComponent<global::Pickup>();
        if (pickupComponent == null || !__instance._pickupInProgressServer || t != __instance._pickupObjectServer || __instance._pickupProgressServer > 0.25f || pickupComponent.info.locked)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var pickup = Features.Wrappers.Pickup.Get(pickupComponent);
        var ev = new PlayerPickingUpItemEventArgs(player, pickup);
        PlayerEvents.OnPlayerPickingUpItem(ev);

        return ev.IsAllowed;
    }
#elif SERVER_GE_14
    public static void Postfix(SearchCoordinator __instance, ref SearchSession? session, ref ISearchCompletor completor)
    {
        if (__instance == null || session == null || completor is not PickupSearchCompletor pickupCompletor)
            return;

        var targetPickup = pickupCompletor.TargetPickup;
        if (targetPickup == null)
            return;

        var player = Features.Wrappers.Player.Get(__instance.Hub.gameObject);
        if (player == null)
            return;

        var pickup = Features.Wrappers.Pickup.Get(targetPickup);
        var ev = new PlayerPickingUpItemEventArgs(player, pickup);
        PlayerEvents.OnPlayerPickingUpItem(ev);

        if (!ev.IsAllowed)
        {
            session = null;
            completor = null;
        }
    }
#elif SERVER_GE_10
    public static void Postfix(SearchCoordinator __instance, ref SearchSession? session, ref SearchCompletor completor)
    {
        if (__instance == null || session == null || completor == null)
            return;

        var targetPickup = completor.TargetPickup;
        if (targetPickup == null)
            return;

        var player = Features.Wrappers.Player.Get(__instance.Hub.gameObject);
        if (player == null)
            return;

        var pickup = Features.Wrappers.Pickup.Get(targetPickup);
        var ev = new PlayerPickingUpItemEventArgs(player, pickup);
        PlayerEvents.OnPlayerPickingUpItem(ev);

        if (!ev.IsAllowed)
        {
            session = null;
            completor = null;
        }
    }
#endif
}
