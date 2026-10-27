using System.Reflection;

using HarmonyLib;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using InventorySystem;
using InventorySystem.Items;
#endif

using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
[HarmonyPatch(typeof(Inventory), "CmdDropItem")]
#elif SERVER_IS_9 || SERVER_IS_10
[HarmonyPatch(typeof(Inventory), nameof(Inventory.CallCmdDropItem))]
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch]
#endif
public class DroppingItemPatch
{
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
    public static bool Prefix(Inventory __instance, int itemInventoryIndex, int itemId)
    {
        if (__instance == null || itemInventoryIndex < 0 || itemInventoryIndex >= __instance.items.Count)
            return true;

        var rawItem = __instance.items[itemInventoryIndex];
        if (rawItem.id != itemId)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var item = new Features.Wrappers.Item(player, rawItem);
        var ev = new PlayerDroppingItemEventArgs(player, item);
        PlayerEvents.OnPlayerDroppingItem(ev);

        return ev.IsAllowed;
    }
#elif SERVER_IS_9 || SERVER_IS_10
    public static bool Prefix(Inventory __instance, int itemInventoryIndex)
    {
        if (__instance == null || itemInventoryIndex < 0 || itemInventoryIndex >= __instance.items.Count)
            return true;

        var rawItem = __instance.items[itemInventoryIndex];
        if (rawItem.id != __instance.curItem)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var item = new Features.Wrappers.Item(player, rawItem);
        var ev = new PlayerDroppingItemEventArgs(player, item);
        PlayerEvents.OnPlayerDroppingItem(ev);

        return ev.IsAllowed;
    }
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public static MethodBase TargetMethod()
    {
        return AccessTools.Method(typeof(Inventory), "UserCode_CmdDropItem__UInt16__Boolean")
            ?? AccessTools.Method(typeof(Inventory), "UserCode_CmdDropItem");
    }

    public static bool Prefix(Inventory __instance, ushort itemSerial)
    {
        if (__instance == null || !__instance.UserInventory.Items.TryGetValue(itemSerial, out var itemBase) || itemBase == null || !itemBase.CanHolster())
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var item = new Features.Wrappers.Item(player, itemBase);
        var ev = new PlayerDroppingItemEventArgs(player, item);
        PlayerEvents.OnPlayerDroppingItem(ev);

        if (!ev.IsAllowed)
        {
            __instance.SendItemsNextFrame = true;
            return false;
        }

        return true;
    }
#endif
}
