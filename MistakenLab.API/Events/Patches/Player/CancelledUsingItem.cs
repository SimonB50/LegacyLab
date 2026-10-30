using HarmonyLib;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using InventorySystem.Items.Usables;
using Mirror;
#endif

using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_9 || SERVER_IS_10
[HarmonyPatch(typeof(ConsumableAndWearableItems), "SendRpc")]
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch(typeof(UsableItemsController), "ServerReceivedStatus")]
#endif
public class CancelledUsingItemPatch
{
#if SERVER_IS_9
    public static void Postfix(ConsumableAndWearableItems __instance, ConsumableAndWearableItems.HealAnimation animation, int mid)
    {
        if (__instance == null || animation != ConsumableAndWearableItems.HealAnimation.CancelHealing)
            return;

        if (mid < 0 || __instance.usableItems == null || mid >= __instance.usableItems.Length)
            return;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return;

        var rawType = __instance.usableItems[mid].inventoryID;
        var info = new Inventory.SyncItemInfo { id = rawType };
        var item = new Features.Wrappers.Item(player, info);

        PlayerEvents.OnPlayerCancelledUsingItem(new PlayerCancelledUsingItemEventArgs(player, item));
    }
#elif SERVER_IS_10
    public static void Postfix(ConsumableAndWearableItems __instance, ConsumableAndWearableItems.HealAnimation healAnimation, int mid)
    {
        if (__instance == null || healAnimation != ConsumableAndWearableItems.HealAnimation.CancelHealing)
            return;

        if (mid < 0 || __instance.usableItems == null || mid >= __instance.usableItems.Length)
            return;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return;

        var rawType = __instance.usableItems[mid].inventoryID;
        var info = new Inventory.SyncItemInfo { id = rawType };
        var item = new Features.Wrappers.Item(player, info);

        PlayerEvents.OnPlayerCancelledUsingItem(new PlayerCancelledUsingItemEventArgs(player, item));
    }
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public static bool Prefix(NetworkConnection conn, StatusMessage msg)
    {
        if (msg.Status != StatusMessage.StatusType.Cancel)
            return true;

        if (conn?.identity?.gameObject == null)
            return true;

        var player = Features.Wrappers.Player.Get(conn.identity.gameObject);
        if (player == null)
            return true;

        Features.Wrappers.Item item = null;
        if (player.Inventory != null && player.Inventory.UserInventory.Items.TryGetValue(msg.ItemSerial, out var itemBase) && itemBase != null)
        {
            item = new Features.Wrappers.Item(player, itemBase);
        }

        if (item == null)
            item = player.CurrentItem;

        var ev = new PlayerCancelledUsingItemEventArgs(player, item);
        PlayerEvents.OnPlayerCancelledUsingItem(ev);

        return true;
    }
#endif
}
