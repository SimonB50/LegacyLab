using System.Collections.Generic;

using HarmonyLib;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using InventorySystem;
#endif

using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
[HarmonyPatch(typeof(Inventory), "CmdSyncItem")]
#elif SERVER_IS_9 || SERVER_IS_10
[HarmonyPatch(typeof(Inventory), nameof(Inventory.CallCmdSyncItem))]
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch(typeof(Inventory), nameof(Inventory.ServerSelectItem))]
#endif
public class ChangingItemPatch
{
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
    internal static readonly HashSet<int> PendingWeaponInterrupts = new();

    public static bool Prefix(Inventory __instance, int i)
    {
        if (__instance == null)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        if (i == -1 && PendingWeaponInterrupts.Remove(player.Id))
        {
            __instance.NetworkcurItem = __instance.curItem;
            Features.NetworkHelper.SendUpdateVarsMessage(player.NetworkIdentity, __instance, player, 2U);
            return false;
        }

        if (__instance.curItem == i)
            return true;

        var oldType = __instance.curItem < 0 ? Enums.ItemType.None : new Enums.ItemType(__instance.curItem);
        var newType = i < 0 ? Enums.ItemType.None : new Enums.ItemType(i);

        Features.Wrappers.Item newItem = null;
        if (i >= 0)
        {
            for (int idx = 0; idx < __instance.items.Count; idx++)
            {
                if (__instance.items[idx].id == i)
                {
                    newItem = new Features.Wrappers.Item(player, __instance.items[idx]);
                    break;
                }
            }
        }

        var ev = new PlayerChangingItemEventArgs(player, oldType, newType, newItem);
        PlayerEvents.OnPlayerChangingItem(ev);

        if (!ev.IsAllowed)
        {
            __instance.NetworkcurItem = __instance.curItem;
            Features.NetworkHelper.SendUpdateVarsMessage(player.NetworkIdentity, __instance, player, 2U);
            return false;
        }

        return true;
    }
#elif SERVER_IS_9 || SERVER_IS_10
    public static bool Prefix(Inventory __instance, global::ItemType i)
    {
        if (__instance == null || __instance.curItem == i)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var oldType = new Enums.ItemType(__instance.curItem);
        var newType = new Enums.ItemType(i);

        Features.Wrappers.Item newItem = null;
        if (i != global::ItemType.None)
        {
            for (int idx = 0; idx < __instance.items.Count; idx++)
            {
                if (__instance.items[idx].id == i)
                {
                    newItem = new Features.Wrappers.Item(player, __instance.items[idx]);
                    break;
                }
            }
        }

        var ev = new PlayerChangingItemEventArgs(player, oldType, newType, newItem);
        PlayerEvents.OnPlayerChangingItem(ev);

        if (!ev.IsAllowed)
        {
            __instance.SetCurItem(__instance.curItem);
            return false;
        }

        return true;
    }
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public static bool Prefix(Inventory __instance, ushort itemSerial)
    {
        if (__instance == null || itemSerial == __instance.CurItem.SerialNumber)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var oldType = new Enums.ItemType(__instance.CurItem.TypeId);
        var newType = Enums.ItemType.None;
        Features.Wrappers.Item newItem = null;

        if (itemSerial != 0 && __instance.UserInventory.Items.TryGetValue(itemSerial, out var itemBase) && itemBase != null)
        {
            newType = new Enums.ItemType(itemBase.ItemTypeId);
            newItem = new Features.Wrappers.Item(player, itemBase);
        }

        var ev = new PlayerChangingItemEventArgs(player, oldType, newType, newItem);
        PlayerEvents.OnPlayerChangingItem(ev);

        if (!ev.IsAllowed)
        {
            __instance.NetworkCurItem = __instance.CurItem;
            __instance.SendItemsNextFrame = true;
            return false;
        }

        return true;
    }
#endif
}
