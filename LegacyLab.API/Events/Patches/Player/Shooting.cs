using HarmonyLib;
using LegacyLab.API.Events.EventArgs.Player;
using UnityEngine;

#if SERVER_GE_11 && SERVER_LE_13
using InventorySystem.Items.Firearms.BasicMessages;
using Mirror;
#elif SERVER_GE_14
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Modules.Misc;

using RelativePositioning;
#endif

// Cancelling stops everything other players would see or hear (v5 RpcSyncAudio/RpcSyncAnim, v6-v10 RpcConfirmShot,
// v11+ GunAudioMessage), the damage and the ammo use (v11+ resends StatusMessage). The shooter's own first-person
// animation, sound and recoil cannot be cancelled on any version: the client plays them before sending the shot.
// NW PluginAPI's PlayerShotWeaponEvent (v12-v13) runs later, after ammo and sound, and only skips the hit.
// v14+: the event fires when the server processes a queued shot, after LabAPI's ShootingWeapon (cancelling that one
// skips ours); cancelling skips the shot itself (ammo, sound for other players, damage). LabAPI's ShotWeapon still
// fires and the client's ammo display is resynced by the game's response.
namespace LegacyLab.API.Events.Patches.Player;

#if SERVER_LE_8
[HarmonyPatch(typeof(WeaponManager), "CmdShoot")]
#elif SERVER_GE_9 && SERVER_LE_10
[HarmonyPatch(typeof(WeaponManager), nameof(WeaponManager.CallCmdShoot))]
#elif SERVER_GE_11 && SERVER_LE_13
[HarmonyPatch(typeof(FirearmBasicMessagesHandler), "ServerShotReceived")]
#elif SERVER_GE_14
[HarmonyPatch(typeof(ShotBacktrackData), nameof(ShotBacktrackData.ProcessShot))]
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
#elif SERVER_GE_6 && SERVER_LE_7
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
#elif SERVER_GE_8 && SERVER_LE_9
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
#elif SERVER_GE_14
    public static bool Prefix(ref ShotBacktrackData __instance, Firearm firearm)
    {
        if (firearm == null || firearm.Owner == null)
            return true;

        var player = Features.Wrappers.Player.Get(firearm.Owner.gameObject);
        if (player == null)
            return true;

        Features.Wrappers.Player targetPlayer = __instance.HasPrimaryTarget && __instance.PrimaryTargetHub != null
            ? Features.Wrappers.Player.Get(__instance.PrimaryTargetHub.gameObject)
            : null;

        Vector3 sourcePos = __instance.RelativeOwnerPosition.Position;
        Vector3 targetPos = targetPlayer != null ? __instance.PrimaryTargetRelativePosition.Position : Vector3.zero;
        Vector3 dir = WaypointBase.TryGetWaypoint(__instance.RelativeOwnerPosition.WaypointId, out WaypointBase waypoint)
            ? waypoint.GetWorldspaceRotation(__instance.RelativeOwnerRotation) * Vector3.forward
            : player.Rotation * Vector3.forward;

        var ev = new PlayerShootingEventArgs(player, player.CurrentItem, targetPlayer, sourcePos, targetPos, dir);
        PlayerEvents.OnPlayerShooting(ev);
        return ev.IsAllowed;
    }
#elif SERVER_GE_11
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
