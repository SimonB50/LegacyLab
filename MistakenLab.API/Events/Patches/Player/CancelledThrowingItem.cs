using HarmonyLib;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using InventorySystem.Items.ThrowableProjectiles;
using Mirror;
#endif

using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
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
