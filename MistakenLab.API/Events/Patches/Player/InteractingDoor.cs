using System;
using System.Linq;

using HarmonyLib;

#if SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using Interactables.Interobjects.DoorUtils;
#endif

using MistakenLab.API.Events.EventArgs.Player;

#if SERVER_IS_12 || SERVER_IS_13
using PlayerRoles;
#endif

using UnityEngine;

using DoorWrapper = MistakenLab.API.Features.Wrappers.Door;
using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
[HarmonyPatch(typeof(global::PlayerInteract), nameof(global::PlayerInteract.CmdOpenDoor))]
public static class PlayerInteractCmdOpenDoorPatch
{
    public static bool Prefix(global::PlayerInteract __instance, [HarmonyArgument(0)] GameObject doorId)
    {
        return InteractingDoorPatchHandler.Handle(__instance, doorId);
    }
}
#elif SERVER_IS_9
[HarmonyPatch(typeof(global::PlayerInteract), nameof(global::PlayerInteract.CallCmdOpenDoor))]
public static class PlayerInteractCallCmdOpenDoorPatch
{
    public static bool Prefix(global::PlayerInteract __instance, [HarmonyArgument(0)] GameObject doorId)
    {
        return InteractingDoorPatchHandler.Handle(__instance, doorId);
    }
}
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch(typeof(DoorVariant), nameof(DoorVariant.ServerInteract))]
public static class DoorVariantServerInteractPatch
{
    public static bool Prefix(DoorVariant __instance, ReferenceHub ply, byte colliderId)
    {
        if (ply == null || __instance == null)
        {
            return true;
        }

        PlayerWrapper player = PlayerWrapper.Get(ply.gameObject);
        DoorWrapper door = DoorWrapper.Get(__instance);
        if (player == null || door == null)
        {
            return true;
        }

        if (!__instance.AllowInteracting(ply, colliderId))
        {
            return true;
        }

        bool canOpen = true;
#if SERVER_IS_12 || SERVER_IS_13
        if (__instance.ActiveLocks > 0 && !ply.serverRoles.BypassMode)
#else
        if (__instance.ActiveLocks > 0)
#endif
        {
            DoorLockMode mode = DoorLockUtils.GetMode((DoorLockReason)__instance.ActiveLocks);
            bool canCloseFlag = (mode & DoorLockMode.CanClose) != 0;
            bool canOpenFlag = (mode & DoorLockMode.CanOpen) != 0;
            bool scpOverrideFlag = (mode & DoorLockMode.ScpOverride) != 0;

#if SERVER_IS_10 || SERVER_IS_11
            bool isScp = ply.characterClassManager.CurRole.team == Team.SCP;
#elif SERVER_IS_12 || SERVER_IS_13
            bool isScp = ply.IsSCP(true);
#endif

            if ((!canCloseFlag || !canOpenFlag)
                && (!scpOverrideFlag || !isScp)
                && (mode == DoorLockMode.FullLock || (__instance.TargetState && !canCloseFlag) || (!__instance.TargetState && !canOpenFlag)))
            {
                canOpen = false;
            }
        }

        if (canOpen)
        {
#if SERVER_IS_10
            canOpen = ply.characterClassManager.CurClass == RoleType.Scp079 || __instance.RequiredPermissions.CheckPermissions(ply.inventory.curItem, ply);
#elif SERVER_IS_11
            canOpen = ply.characterClassManager.CurClass == RoleType.Scp079 || __instance.RequiredPermissions.CheckPermissions(ply.inventory.CurInstance, ply);
#elif SERVER_IS_12 || SERVER_IS_13
            canOpen = ply.GetRoleId() == RoleTypeId.Scp079 || __instance.RequiredPermissions.CheckPermissions(ply.inventory.CurInstance, ply);
#endif
        }

        var ev = new InteractingDoorEventArgs(player, door, canOpen);
        PlayerEvents.OnInteractingDoor(ev);

        if (!ev.IsAllowed)
        {
            return false;
        }

        if (ev.CanOpen)
        {
            __instance.NetworkTargetState = !__instance.TargetState;
            PlayerEvents.OnInteractedDoor(new InteractedDoorEventArgs(player, door, __instance.TargetState));
            return false;
        }

        __instance.PermissionsDenied(ply, colliderId);
        DoorEvents.TriggerAction(__instance, DoorAction.AccessDenied, ply);
        return false;
    }
}
#endif

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
internal static class InteractingDoorPatchHandler
{
    public static bool Handle(global::PlayerInteract interact, GameObject doorId)
    {
        if (interact == null || doorId == null)
        {
            return true;
        }

        global::Door baseDoor = doorId.GetComponent<global::Door>();
        if (baseDoor == null)
        {
            return true;
        }

        PlayerWrapper player = PlayerWrapper.Get(interact.gameObject);
        DoorWrapper door = DoorWrapper.Get(baseDoor);
        if (player == null || door == null)
        {
            return true;
        }

        bool withinRange = false;
        if (baseDoor.buttons.Count == 0)
        {
#if SERVER_IS_7 || SERVER_IS_8
            withinRange = interact.ChckDis(doorId.transform.position, 1f);
#else
            withinRange = interact.ChckDis(doorId.transform.position);
#endif
        }
        else
        {
            foreach (GameObject btn in baseDoor.buttons)
            {
                if (btn != null)
                {
#if SERVER_IS_7 || SERVER_IS_8
                    if (interact.ChckDis(btn.transform.position, 1f))
#else
                    if (interact.ChckDis(btn.transform.position))
#endif
                    {
                        withinRange = true;
                        break;
                    }
                }
            }
        }

        if (!withinRange)
        {
            return true;
        }

        bool canOpen = false;
        var sr = interact.GetComponent<ServerRoles>();
        var inv = interact.GetComponent<Inventory>();

#if !SERVER_IS_5 && !SERVER_IS_6
        if (sr != null && sr.BypassMode)
        {
            canOpen = true;
        }
        else
#endif
        if (!baseDoor.locked)
        {
            if (string.IsNullOrEmpty(baseDoor.permissionLevel))
            {
                canOpen = true;
            }
            else if (string.Equals(baseDoor.permissionLevel, "CHCKPOINT_ACC", StringComparison.OrdinalIgnoreCase) && player.Team == Team.SCP)
            {
                canOpen = true;
            }
            else if (inv != null)
            {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
                if (inv.curItem >= 0 && inv.curItem < inv.availableItems.Length && inv.availableItems[inv.curItem].permissions != null)
                {
                    foreach (string perm in inv.availableItems[inv.curItem].permissions)
                    {
                        if (string.Equals(perm, baseDoor.permissionLevel, StringComparison.OrdinalIgnoreCase))
                        {
                            canOpen = true;
                            break;
                        }
                    }
                }
#elif SERVER_IS_9
                var cur = inv.GetItemByID(inv.curItem);
                if (cur.permissions != null && cur.permissions.Contains(baseDoor.permissionLevel))
                {
                    canOpen = true;
                }
#endif
            }
        }

        var ev = new InteractingDoorEventArgs(player, door, canOpen);
        PlayerEvents.OnInteractingDoor(ev);

        if (!ev.IsAllowed)
        {
            return false;
        }

        if (ev.CanOpen)
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7
            baseDoor.ChangeState();
#else
            baseDoor.ChangeState(false);
#endif
            PlayerEvents.OnInteractedDoor(new InteractedDoorEventArgs(player, door, baseDoor.isOpen));
            return false;
        }

        interact.CallRpcDenied(doorId);
        return false;
    }
}
#endif
