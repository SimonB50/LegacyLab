using System.Collections;
using System.Collections.Generic;

using HarmonyLib;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using InventorySystem.Items.Firearms.BasicMessages;
using Mirror;
#endif

using MistakenLab.API.Events.EventArgs.Player;

using UnityEngine;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_5
[HarmonyPatch(typeof(WeaponManager), "CmdDoAnimation")]
public class ReloadingWeaponAnimationPatch
{
    public static bool Prefix(WeaponManager __instance, string triggername)
    {
        if (__instance == null)
            return true;

        if (triggername == "Shoot")
            return !ReloadingWeaponPatch.IsShootBlocked(__instance.gameObject);

        if (triggername != "Reload")
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        var ev = new PlayerReloadingWeaponEventArgs(player, player.CurrentItem);
        PlayerEvents.OnPlayerReloadingWeapon(ev);

        if (!ev.IsAllowed)
        {
            ReloadingWeaponPatch.MarkReloadBlocked(player.Id);
            ReloadingWeaponPatch.InterruptClientWeapon(player, __instance);
            return false;
        }

        ReloadingWeaponPatch.MarkReloadAllowed(player.Id);
        return true;
    }
}

[HarmonyPatch(typeof(WeaponManager), "CmdDoAudio")]
public class ReloadingWeaponAudioPatch
{
    public static bool Prefix(WeaponManager __instance, bool isReloading)
    {
        if (__instance == null)
            return true;

        if (isReloading)
            return !ReloadingWeaponPatch.IsReloadBlocked(__instance.gameObject);

        return !ReloadingWeaponPatch.IsShootBlocked(__instance.gameObject);
    }
}
#endif

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
[HarmonyPatch(typeof(WeaponManager), "CmdReload")]
#elif SERVER_IS_9 || SERVER_IS_10
[HarmonyPatch(typeof(WeaponManager), nameof(WeaponManager.CallCmdReload))]
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch(typeof(FirearmBasicMessagesHandler), "ServerRequestReceived")]
#endif
public class ReloadingWeaponPatch
{
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
    private static readonly Dictionary<int, float> BlockedReloadUntil = new();
    private static readonly Dictionary<int, float> AllowedReloadUntil = new();
    private static readonly Dictionary<int, float> BlockedShootUntil = new();

    internal static void MarkReloadBlocked(int playerId)
    {
        if (playerId <= 0)
            return;

        AllowedReloadUntil.Remove(playerId);
        BlockedReloadUntil[playerId] = Time.realtimeSinceStartup + 5f;
    }

    internal static void MarkReloadAllowed(int playerId)
    {
        if (playerId <= 0)
            return;

        BlockedReloadUntil.Remove(playerId);
        AllowedReloadUntil[playerId] = Time.realtimeSinceStartup + 5f;
    }

    internal static void MarkShootBlocked(int playerId)
    {
        if (playerId <= 0)
            return;

        BlockedShootUntil[playerId] = Time.realtimeSinceStartup + 0.5f;
    }

    internal static bool IsReloadBlocked(GameObject go)
    {
        var player = Features.Wrappers.Player.Get(go);
        return player != null &&
               BlockedReloadUntil.TryGetValue(player.Id, out float until) &&
               Time.realtimeSinceStartup <= until;
    }

    internal static bool IsShootBlocked(GameObject go)
    {
        var player = Features.Wrappers.Player.Get(go);
        return player != null &&
               BlockedShootUntil.TryGetValue(player.Id, out float until) &&
               Time.realtimeSinceStartup <= until;
    }

    private static bool ConsumeReloadBlocked(int playerId)
    {
        if (!BlockedReloadUntil.TryGetValue(playerId, out float until))
            return false;

        BlockedReloadUntil.Remove(playerId);
        return Time.realtimeSinceStartup <= until;
    }

    private static bool ConsumeReloadAllowed(int playerId)
    {
        if (!AllowedReloadUntil.TryGetValue(playerId, out float until))
            return false;

        AllowedReloadUntil.Remove(playerId);
        return Time.realtimeSinceStartup <= until;
    }

    internal static void InterruptClientWeapon(Features.Wrappers.Player player, WeaponManager weaponManager)
    {
        if (player?.NetworkIdentity == null || weaponManager == null)
            return;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        var inv = weaponManager.GetComponent<Inventory>();
        if (inv != null && inv.curItem >= 0)
        {
            int realItem = inv.curItem;
            ChangingItemPatch.PendingWeaponInterrupts.Add(player.Id);
            Features.NetworkHelper.SendFakeSyncVars(
                player.NetworkIdentity,
                inv,
                () => inv.curItem = -1,
                () => inv.curItem = realItem,
                player,
                2U);
            weaponManager.StartCoroutine(RestoreClientItemCoroutine(player, inv, realItem));
        }
#elif SERVER_IS_9 || SERVER_IS_10
        InterruptClientReload(player, weaponManager);
#endif
    }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
    private static IEnumerator RestoreClientItemCoroutine(Features.Wrappers.Player player, Inventory inv, int realItem)
    {
        yield return new WaitForSeconds(0.08f);
        if (player?.NetworkIdentity != null && inv != null)
        {
            ChangingItemPatch.PendingWeaponInterrupts.Remove(player.Id);
            if (inv.curItem < 0)
                inv.curItem = realItem;
            Features.NetworkHelper.SendUpdateVarsMessage(player.NetworkIdentity, inv, player, 2U);
        }
    }
#endif

#if SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
    internal static void InterruptClientReload(Features.Wrappers.Player player, WeaponManager weaponManager)
    {
        if (player?.NetworkIdentity == null || weaponManager == null)
            return;

        sbyte realWeapon = (sbyte)weaponManager.curWeapon;
        if (realWeapon < 0)
            return;

        Features.NetworkHelper.SendFakeSyncVars(
            player.NetworkIdentity,
            weaponManager,
            () => weaponManager.curWeapon = -1,
            () => weaponManager.curWeapon = realWeapon,
            player,
            2U);
        weaponManager.StartCoroutine(RestoreCurWeaponCoroutine(player, weaponManager, realWeapon));
    }

    private static IEnumerator RestoreCurWeaponCoroutine(Features.Wrappers.Player player, WeaponManager weaponManager, sbyte realWeapon)
    {
        yield return new WaitForSeconds(0.08f);
        if (player?.NetworkIdentity != null && weaponManager != null)
        {
            Features.NetworkHelper.SendFakeSyncVars(
                player.NetworkIdentity,
                weaponManager,
                () => weaponManager.curWeapon = realWeapon,
                () => weaponManager.curWeapon = realWeapon,
                player,
                2U);
        }
    }
#endif
#endif

#if SERVER_IS_5
    public static bool Prefix(WeaponManager __instance, int type)
    {
        _ = type;
        if (__instance == null)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        if (ConsumeReloadBlocked(player.Id))
        {
            InterruptClientWeapon(player, __instance);
            return false;
        }

        if (ConsumeReloadAllowed(player.Id))
            return true;

        var ev = new PlayerReloadingWeaponEventArgs(player, player.CurrentItem);
        PlayerEvents.OnPlayerReloadingWeapon(ev);

        if (!ev.IsAllowed)
        {
            InterruptClientWeapon(player, __instance);
            return false;
        }

        return true;
    }
#elif SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
    public static bool Prefix(WeaponManager __instance, bool animationOnly)
    {
        if (__instance == null)
            return true;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return true;

        if (!animationOnly)
        {
            if (ConsumeReloadBlocked(player.Id))
                return false;

            if (ConsumeReloadAllowed(player.Id))
                return true;
        }

        var ev = new PlayerReloadingWeaponEventArgs(player, player.CurrentItem);
        PlayerEvents.OnPlayerReloadingWeapon(ev);

        if (!ev.IsAllowed)
        {
            if (animationOnly)
                MarkReloadBlocked(player.Id);

            InterruptClientReload(player, __instance);
            return false;
        }

        if (animationOnly)
            MarkReloadAllowed(player.Id);

        return true;
    }
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public static bool Prefix(NetworkConnection conn, RequestMessage msg)
    {
        if (msg.Request != RequestType.Reload && msg.Request != RequestType.Unload)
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
