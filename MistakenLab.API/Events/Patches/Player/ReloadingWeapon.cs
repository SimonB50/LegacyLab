using HarmonyLib;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using InventorySystem.Items.Firearms.BasicMessages;
using Mirror;
#endif

using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
[HarmonyPatch(typeof(WeaponManager), "CmdReload")]
#elif SERVER_IS_9 || SERVER_IS_10
[HarmonyPatch(typeof(WeaponManager), nameof(WeaponManager.CallCmdReload))]
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch(typeof(FirearmBasicMessagesHandler), "ServerRequestReceived")]
#endif
public class ReloadingWeaponPatch
{
#if SERVER_IS_5
    public static bool Prefix(WeaponManager __instance, int type)
    {
        if (__instance == null)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var ev = new PlayerReloadingWeaponEventArgs(player, player.CurrentItem);
        PlayerEvents.OnPlayerReloadingWeapon(ev);

        return ev.IsAllowed;
    }
#elif SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
    public static bool Prefix(WeaponManager __instance, bool animationOnly)
    {
        if (__instance == null)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var ev = new PlayerReloadingWeaponEventArgs(player, player.CurrentItem);
        PlayerEvents.OnPlayerReloadingWeapon(ev);

        return ev.IsAllowed;
    }
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public static bool Prefix(NetworkConnection conn, RequestMessage msg)
    {
        if (msg.Request != RequestType.Reload)
            return true;

        if (conn?.identity?.gameObject == null)
            return true;

        var player = Features.Wrappers.Player.Get(conn.identity.gameObject);
        if (player == null)
            return true;

        var ev = new PlayerReloadingWeaponEventArgs(player, player.CurrentItem);
        PlayerEvents.OnPlayerReloadingWeapon(ev);

        if (!ev.IsAllowed)
        {
            if (ReferenceHub.TryGetHub(conn.identity.gameObject, out var hub) && hub.inventory?.CurInstance is InventorySystem.Items.Firearms.Firearm firearm)
            {
                conn.Send(new StatusMessage(firearm.ItemSerial, firearm.Status));
            }

            return false;
        }

        return true;
    }
#endif
}
