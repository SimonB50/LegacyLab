using HarmonyLib;
using UnityEngine;

#if SERVER_GE_11
using InventorySystem.Items.ThrowableProjectiles;
using Mirror;
#endif

using LegacyLab.API.Events.EventArgs.Player;

namespace LegacyLab.API.Events.Patches.Player;

#if SERVER_LE_8
[HarmonyPatch(typeof(GrenadeManager), "CmdThrowGrenade")]
#elif SERVER_GE_9 && SERVER_LE_10
[HarmonyPatch(typeof(Grenades.GrenadeManager), nameof(Grenades.GrenadeManager.CallCmdThrowGrenade))]
#elif SERVER_GE_11
[HarmonyPatch(typeof(ThrowableNetworkHandler), "ServerProcessRequest")]
#endif
public class ThrowingItemPatch
{
#if SERVER_LE_6
    public static bool Prefix(GrenadeManager __instance, int gId, int itemIndex, out Features.Wrappers.Item __state)
    {
        __state = null;
        if (__instance == null || __instance.inv == null || __instance.grenades == null || gId < 0 || gId >= __instance.grenades.Length)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        // The client empties its hand before sending the throw, so the grenade comes from the inventory.
        __state = FindGrenade(player, __instance.inv, __instance.grenades[gId].inventoryID, itemIndex);
        if (__state == null)
            return true;

        var ev = new PlayerThrowingItemEventArgs(player, __state, isFullForce: true);
        PlayerEvents.OnPlayerThrowingItem(ev);

        if (!ev.IsAllowed)
        {
            // Give the grenade back to the hand the client already emptied.
            __instance.inv.NetworkcurItem = __instance.grenades[gId].inventoryID;
            __state = null;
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
#elif SERVER_GE_7 && SERVER_LE_8
    public static bool Prefix(GrenadeManager __instance, int id, int ti, Vector3 direction, bool slowThrow, out Features.Wrappers.Item __state)
    {
        __state = null;
        if (__instance == null || __instance.inv == null || __instance.availableGrenades == null || id < 0 || id >= __instance.availableGrenades.Length)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        // The client empties its hand before sending the throw, so the grenade comes from the inventory.
        __state = FindGrenade(player, __instance.inv, __instance.availableGrenades[id].inventoryID, -1);
        if (__state == null)
            return true;

        bool isFullForce = !slowThrow;
        var ev = new PlayerThrowingItemEventArgs(player, __state, isFullForce);
        PlayerEvents.OnPlayerThrowingItem(ev);

        if (!ev.IsAllowed)
        {
            // Give the grenade back to the hand the client already emptied.
            __instance.inv.NetworkcurItem = __instance.availableGrenades[id].inventoryID;
            __state = null;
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
#elif SERVER_GE_9 && SERVER_LE_10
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
#elif SERVER_GE_11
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
#elif SERVER_GE_12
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

#if SERVER_LE_8
    private static Features.Wrappers.Item FindGrenade(Features.Wrappers.Player player, Inventory inventory, int inventoryId, int preferredIndex)
    {
        if (preferredIndex >= 0 && preferredIndex < inventory.items.Count && inventory.items[preferredIndex].id == inventoryId)
            return new Features.Wrappers.Item(player, inventory.items[preferredIndex]);

        for (int i = 0; i < inventory.items.Count; i++)
        {
            if (inventory.items[i].id == inventoryId)
                return new Features.Wrappers.Item(player, inventory.items[i]);
        }

        return null;
    }
#endif
}
