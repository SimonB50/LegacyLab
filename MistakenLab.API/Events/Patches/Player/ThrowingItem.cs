using HarmonyLib;
using UnityEngine;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using InventorySystem.Items.ThrowableProjectiles;
using Mirror;
#endif

using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
[HarmonyPatch(typeof(GrenadeManager), "CmdThrowGrenade")]
#elif SERVER_IS_9 || SERVER_IS_10
[HarmonyPatch(typeof(Grenades.GrenadeManager), nameof(Grenades.GrenadeManager.CallCmdThrowGrenade))]
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch(typeof(ThrowableNetworkHandler), "ServerProcessRequest")]
#endif
public class ThrowingItemPatch
{
#if SERVER_IS_5 || SERVER_IS_6
    public static bool Prefix(GrenadeManager __instance, int gId, int itemIndex, out Features.Wrappers.Item __state)
    {
        __state = null;
        if (__instance == null)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        __state = player.CurrentItem;
        var ev = new PlayerThrowingItemEventArgs(player, __state, isFullForce: true);
        PlayerEvents.OnPlayerThrowingItem(ev);

        if (!ev.IsAllowed)
        {
            if (__instance.inv != null)
            {
                __instance.inv.NetworkcurItem = __instance.inv.curItem;
            }

            return false;
        }

        return true;
    }

    public static void Postfix(GrenadeManager __instance, Features.Wrappers.Item __state)
    {
        if (__instance == null || __state == null)
            return;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return;

        PlayerEvents.OnPlayerThrownItem(new PlayerThrownItemEventArgs(player, __state));
    }
#elif SERVER_IS_7 || SERVER_IS_8
    public static bool Prefix(GrenadeManager __instance, int id, int ti, Vector3 direction, bool slowThrow, out Features.Wrappers.Item __state)
    {
        __state = null;
        if (__instance == null)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        __state = player.CurrentItem;
        bool isFullForce = !slowThrow;
        var ev = new PlayerThrowingItemEventArgs(player, __state, isFullForce);
        PlayerEvents.OnPlayerThrowingItem(ev);

        if (!ev.IsAllowed)
        {
            if (__instance.inv != null)
            {
                __instance.inv.NetworkcurItem = __instance.inv.curItem;
            }

            return false;
        }

        return true;
    }

    public static void Postfix(GrenadeManager __instance, Features.Wrappers.Item __state)
    {
        if (__instance == null || __state == null)
            return;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return;

        PlayerEvents.OnPlayerThrownItem(new PlayerThrownItemEventArgs(player, __state));
    }
#elif SERVER_IS_9 || SERVER_IS_10
    public static bool Prefix(Grenades.GrenadeManager __instance, int id, bool slowThrow, double time, out Features.Wrappers.Item __state)
    {
        __state = null;
        if (__instance == null)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        __state = player.CurrentItem;
        bool isFullForce = !slowThrow;
        var ev = new PlayerThrowingItemEventArgs(player, __state, isFullForce);
        PlayerEvents.OnPlayerThrowingItem(ev);

        if (!ev.IsAllowed)
        {
            if (player.Inventory != null)
            {
                player.Inventory.SetCurItem(player.Inventory.curItem);
            }

            return false;
        }

        return true;
    }

    public static void Postfix(Grenades.GrenadeManager __instance, Features.Wrappers.Item __state)
    {
        if (__instance == null || __state == null)
            return;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return;

        PlayerEvents.OnPlayerThrownItem(new PlayerThrownItemEventArgs(player, __state));
    }
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public static bool Prefix(NetworkConnection conn, ThrowableNetworkHandler.ThrowableItemRequestMessage msg, out Features.Wrappers.Item __state)
    {
        __state = null;
        if (msg.Request != ThrowableNetworkHandler.RequestType.ConfirmThrowWeak && msg.Request != ThrowableNetworkHandler.RequestType.ConfirmThrowFullForce)
            return true;

        if (conn?.identity?.gameObject == null)
            return true;

        var player = Features.Wrappers.Player.Get(conn.identity.gameObject);
        if (player == null)
            return true;

        Features.Wrappers.Item item = null;
        if (player.Inventory != null && player.Inventory.UserInventory.Items.TryGetValue(msg.Serial, out var itemBase) && itemBase != null)
        {
            item = new Features.Wrappers.Item(player, itemBase);
        }

        if (item == null)
            item = player.CurrentItem;

        bool isFullForce = msg.Request == ThrowableNetworkHandler.RequestType.ConfirmThrowFullForce;
        var ev = new PlayerThrowingItemEventArgs(player, item, isFullForce);
        PlayerEvents.OnPlayerThrowingItem(ev);

        if (!ev.IsAllowed)
        {
            if (ReferenceHub.TryGetHub(conn.identity.gameObject, out var hub))
            {
                if (hub.inventory?.CurInstance is ThrowableItem throwableItem)
                {
                    throwableItem.ServerProcessCancellation();
                    if (throwableItem.ThrowStopwatch.IsRunning)
                    {
                        throwableItem.CancelStopwatch.Start();
                        throwableItem.ThrowStopwatch.Reset();
#if SERVER_IS_11
                        Utils.Networking.NetworkUtils.SendToAuthenticated(new ThrowableNetworkHandler.ThrowableItemAudioMessage(throwableItem, ThrowableNetworkHandler.RequestType.CancelThrow), 0);
#elif SERVER_IS_12 || SERVER_IS_13
                        Utils.Networking.NetworkUtils.SendToAuthenticated(new ThrowableNetworkHandler.ThrowableItemAudioMessage(throwableItem.ItemSerial, ThrowableNetworkHandler.RequestType.CancelThrow), 0);
#endif
                    }
                }

                if (hub.inventory != null)
                    hub.inventory.SendItemsNextFrame = true;
            }
            else if (player.Inventory != null)
            {
                player.Inventory.SendItemsNextFrame = true;
            }

            return false;
        }

        __state = item;
        return true;
    }

    public static void Postfix(NetworkConnection conn, ThrowableNetworkHandler.ThrowableItemRequestMessage msg, Features.Wrappers.Item __state)
    {
        if (__state == null || conn?.identity?.gameObject == null)
            return;

        var player = Features.Wrappers.Player.Get(conn.identity.gameObject);
        if (player == null)
            return;

        PlayerEvents.OnPlayerThrownItem(new PlayerThrownItemEventArgs(player, __state));
    }
#endif
}
