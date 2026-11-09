using HarmonyLib;

#if SERVER_GE_11
using InventorySystem.Items.Usables;
using Mirror;
#endif

using LegacyLab.API.Events.EventArgs.Player;

namespace LegacyLab.API.Events.Patches.Player;

#if SERVER_LE_8
[HarmonyPatch(typeof(Medkit), "CmdUseMedkit")]
#elif SERVER_GE_9 && SERVER_LE_10
[HarmonyPatch(typeof(ConsumableAndWearableItems), nameof(ConsumableAndWearableItems.CallCmdUseMedicalItem))]
#elif SERVER_GE_11
[HarmonyPatch(typeof(UsableItemsController), "ServerReceivedStatus")]
#endif
public class UsingItemPatch
{
#if SERVER_LE_6
    public static bool Prefix(Medkit __instance)
    {
        if (__instance == null)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var item = player.CurrentItem;
        if (item == null || item.Type != Enums.ItemType.Medkit)
        {
            if (__instance.inv != null)
            {
                for (int i = 0; i < __instance.inv.items.Count; i++)
                {
                    if (__instance.inv.items[i].id == 14)
                    {
                        item = new Features.Wrappers.Item(player, __instance.inv.items[i]);
                        break;
                    }
                }
            }
        }

        var ev = new PlayerUsingItemEventArgs(player, item);
        PlayerEvents.OnPlayerUsingItem(ev);

        return ev.IsAllowed;
    }
#elif SERVER_GE_7 && SERVER_LE_8
    public static bool Prefix(Medkit __instance, int id)
    {
        if (__instance == null)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var item = player.CurrentItem;
        if (__instance.Medkits != null && id >= 0 && id < __instance.Medkits.Length && __instance.inv != null)
        {
            int targetId = __instance.Medkits[id].InventoryID;
            if (item == null || item.Type.Value != targetId)
            {
                for (int i = 0; i < __instance.inv.items.Count; i++)
                {
                    if (__instance.inv.items[i].id == targetId)
                    {
                        item = new Features.Wrappers.Item(player, __instance.inv.items[i]);
                        break;
                    }
                }
            }
        }

        var ev = new PlayerUsingItemEventArgs(player, item);
        PlayerEvents.OnPlayerUsingItem(ev);

        return ev.IsAllowed;
    }
#elif SERVER_GE_9 && SERVER_LE_10
    public static bool Prefix(ConsumableAndWearableItems __instance)
    {
        if (__instance == null || __instance.cooldown > 0f)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var item = player.CurrentItem;
        var ev = new PlayerUsingItemEventArgs(player, item);
        PlayerEvents.OnPlayerUsingItem(ev);

        return ev.IsAllowed;
    }
#elif SERVER_GE_11
    public static bool Prefix(NetworkConnection conn, StatusMessage msg)
    {
        if (msg.Status != StatusMessage.StatusType.Start)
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

        var ev = new PlayerUsingItemEventArgs(player, item);
        PlayerEvents.OnPlayerUsingItem(ev);

        if (!ev.IsAllowed)
        {
            conn.Send(new StatusMessage(StatusMessage.StatusType.Cancel, msg.ItemSerial));
            if (player.Inventory != null)
            {
                player.Inventory.SendItemsNextFrame = true;
            }

            return false;
        }

        return true;
    }
#endif
}
