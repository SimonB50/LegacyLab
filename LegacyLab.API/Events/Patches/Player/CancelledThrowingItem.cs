using HarmonyLib;

#if SERVER_GE_11
using InventorySystem.Items.ThrowableProjectiles;
using Mirror;
#endif

using LegacyLab.API.Events.EventArgs.Player;

namespace LegacyLab.API.Events.Patches.Player;

#if SERVER_GE_11
[HarmonyPatch(typeof(ThrowableNetworkHandler), "ServerProcessRequest")]
public class CancelledThrowingItemPatch
{
    public static bool Prefix(NetworkConnection conn, ThrowableNetworkHandler.ThrowableItemRequestMessage msg)
    {
        if (msg.Request != ThrowableNetworkHandler.RequestType.CancelThrow)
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

        var ev = new PlayerCancelledThrowingItemEventArgs(player, item);
        PlayerEvents.OnPlayerCancelledThrowingItem(ev);

        return true;
    }
}
#endif
