using HarmonyLib;
using MistakenLab.API.Events.EventArgs.Player;
using UnityEngine;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using InventorySystem.Items.Firearms.BasicMessages;
using Mirror;
#endif

// TODO: This event is not working as it should, animation canceling is not existent, and PluginAPI CAN cancel animations, so IT WORKS but not as good as PluginAPI.
namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
[HarmonyPatch(typeof(WeaponManager), "CmdShoot")]
#elif SERVER_IS_9 || SERVER_IS_10
[HarmonyPatch(typeof(WeaponManager), nameof(WeaponManager.CallCmdShoot))]
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch(typeof(FirearmBasicMessagesHandler), "ServerShotReceived")]
#endif
public class ShootingPatch
{
#if SERVER_IS_5
    public static bool Prefix(WeaponManager __instance, string hitboxid, GameObject target, Vector3 hit_start, Vector3 hit_point, Vector3 hit_normal, string itemname)
    {
        if (__instance == null)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var targetPlayer = target != null ? Features.Wrappers.Player.Get(target) : null;
        Vector3 dir = hit_point != Vector3.zero ? (hit_point - hit_start) : (player.Rotation * Vector3.forward);
        var ev = new PlayerShootingEventArgs(player, player.CurrentItem, targetPlayer, hit_start, hit_point, dir, hitboxid);
        PlayerEvents.OnPlayerShooting(ev);

        if (!ev.IsAllowed)
        {
            ReloadingWeaponPatch.MarkShootBlocked(player.Id);
            var inv = __instance.GetComponent<Inventory>();
            if (inv != null)
            {
                int itemIndex = inv.GetItemIndex();
                if (itemIndex >= 0 && itemIndex < inv.items.Count)
                {
                    inv.items.ModifyDuration(itemIndex, inv.items[itemIndex].durability);
                }
            }

            ReloadingWeaponPatch.InterruptClientWeapon(player, __instance);
            return false;
        }

        return true;
    }
#elif SERVER_IS_6 || SERVER_IS_7
    public static bool Prefix(WeaponManager __instance, GameObject target, string hitboxType, Vector3 dir)
    {
        if (__instance == null)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var targetPlayer = target != null ? Features.Wrappers.Player.Get(target) : null;
        Vector3 sourcePos = player.Position;
        Vector3 targetPos = targetPlayer != null ? targetPlayer.Position : Vector3.zero;
        var ev = new PlayerShootingEventArgs(player, player.CurrentItem, targetPlayer, sourcePos, targetPos, dir, hitboxType);
        PlayerEvents.OnPlayerShooting(ev);

        if (!ev.IsAllowed)
        {
            var inv = __instance.GetComponent<Inventory>();
            if (inv != null)
            {
                int itemIndex = inv.GetItemIndex();
                if (itemIndex >= 0 && itemIndex < inv.items.Count)
                {
                    inv.items.ModifyDuration(itemIndex, inv.items[itemIndex].durability);
                }
            }

            ReloadingWeaponPatch.InterruptClientWeapon(player, __instance);
            return false;
        }

        return true;
    }
#elif SERVER_IS_8 || SERVER_IS_9
    public static bool Prefix(WeaponManager __instance, GameObject target, string hitboxType, Vector3 dir, Vector3 sourcePos, Vector3 targetPos)
    {
        if (__instance == null)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var targetPlayer = target != null ? Features.Wrappers.Player.Get(target) : null;
        var ev = new PlayerShootingEventArgs(player, player.CurrentItem, targetPlayer, sourcePos, targetPos, dir, hitboxType);
        PlayerEvents.OnPlayerShooting(ev);

        if (!ev.IsAllowed)
        {
            var inv = __instance.GetComponent<Inventory>();
            if (inv != null)
            {
                int itemIndex = inv.GetItemIndex();
                if (itemIndex >= 0 && itemIndex < inv.items.Count)
                {
                    inv.items.ModifyDuration(itemIndex, inv.items[itemIndex].durability);
                }
            }

            ReloadingWeaponPatch.InterruptClientWeapon(player, __instance);
            return false;
        }

        return true;
    }
#elif SERVER_IS_10
    public static bool Prefix(WeaponManager __instance, GameObject target, HitBoxType hitboxType, Vector3 dir, Vector3 sourcePos, Vector3 targetPos)
    {
        if (__instance == null)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var targetPlayer = target != null ? Features.Wrappers.Player.Get(target) : null;
        var ev = new PlayerShootingEventArgs(player, player.CurrentItem, targetPlayer, sourcePos, targetPos, dir, hitboxType.ToString());
        PlayerEvents.OnPlayerShooting(ev);

        if (!ev.IsAllowed)
        {
            var inv = __instance.GetComponent<Inventory>();
            if (inv != null)
            {
                int itemIndex = inv.GetItemIndex();
                if (itemIndex >= 0 && itemIndex < inv.items.Count)
                {
                    inv.items.ModifyDuration(itemIndex, inv.items[itemIndex].durability);
                }
            }

            ReloadingWeaponPatch.InterruptClientWeapon(player, __instance);
            return false;
        }

        return true;
    }
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public static bool Prefix(NetworkConnection conn, ShotMessage msg)
    {
        if (conn?.identity?.gameObject == null)
            return true;

        var player = Features.Wrappers.Player.Get(conn.identity.gameObject);
        if (player == null)
            return true;

        Features.Wrappers.Player targetPlayer = null;
        if (msg.TargetNetId != 0 && ReferenceHub.TryGetHubNetID(msg.TargetNetId, out var targetHub) && targetHub != null)
        {
            targetPlayer = Features.Wrappers.Player.Get(targetHub.gameObject);
        }

#if SERVER_IS_11
        Vector3 sourcePos = msg.ShooterPosition;
        Vector3 targetPos = msg.TargetPosition;
        Vector3 dir = Quaternion.Euler(msg.ShooterCameraRotation, msg.ShooterCharacterRotation, 0f) * Vector3.forward;
#else
        Vector3 sourcePos = msg.ShooterPosition.Position;
        Vector3 targetPos = msg.TargetPosition.Position;
        Vector3 dir = msg.ShooterCameraRotation * Vector3.forward;
#endif

        var ev = new PlayerShootingEventArgs(player, player.CurrentItem, targetPlayer, sourcePos, targetPos, dir);
        PlayerEvents.OnPlayerShooting(ev);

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
