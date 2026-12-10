using System.Reflection;

using HarmonyLib;

#if SERVER_GE_11
using InventorySystem;
using InventorySystem.Items;
#endif

using LegacyLab.API.Events.EventArgs.Player;

namespace LegacyLab.API.Events.Patches.Player;

#if SERVER_LE_8
[HarmonyPatch(typeof(Inventory), "CmdDropItem")]
#elif SERVER_GE_9 && SERVER_LE_10
[HarmonyPatch(typeof(Inventory), nameof(Inventory.CallCmdDropItem))]
#elif SERVER_GE_11
[HarmonyPatch]
#endif
public class DroppingItemPatch
{
#if SERVER_LE_8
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
#elif SERVER_GE_9 && SERVER_LE_10
    public static bool Prefix(Inventory __instance, int itemInventoryIndex)
    {
        if (__instance == null || itemInventoryIndex < 0 || itemInventoryIndex >= __instance.items.Count)
            return true;

        var rawItem = __instance.items[itemInventoryIndex];

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var item = new Features.Wrappers.Item(player, rawItem);
        var ev = new PlayerDroppingItemEventArgs(player, item);
        PlayerEvents.OnPlayerDroppingItem(ev);

        return ev.IsAllowed;
    }
#elif SERVER_GE_11
    public static MethodBase TargetMethod()
    {
        return AccessTools.Method(typeof(Inventory), "UserCode_CmdDropItem__UInt16__Boolean")
            ?? AccessTools.Method(typeof(Inventory), "UserCode_CmdDropItem");
    }

    public static bool Prefix(Inventory __instance, ushort itemSerial)
    {
#if SERVER_GE_14
        if (__instance == null || !__instance.UserInventory.Items.TryGetValue(itemSerial, out var itemBase) || itemBase == null || !itemBase.AllowDropping)
            return true;
#else
        if (__instance == null || !__instance.UserInventory.Items.TryGetValue(itemSerial, out var itemBase) || itemBase == null || !itemBase.CanHolster())
            return true;
#endif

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
