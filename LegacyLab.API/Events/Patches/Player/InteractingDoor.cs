using System;
using System.Linq;

using HarmonyLib;

#if SERVER_GE_10
using Interactables.Interobjects.DoorUtils;
#endif

using LegacyLab.API.Events.EventArgs.Player;

#if SERVER_GE_12
using PlayerRoles;
#endif

using UnityEngine;

using DoorWrapper = LegacyLab.API.Features.Wrappers.Door;
using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Player;

#if SERVER_LE_8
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
#elif SERVER_GE_14
/// <summary>
/// Replaces <see cref="DoorVariant.ServerInteract"/> (the vanilla logic, LabAPI events and keycard feedback included, is
/// copied) to raise <c>InteractingDoor</c> after LabAPI's InteractingDoor. A locked door is reported with
/// <c>CanOpen = false</c>; setting <c>CanOpen</c> opens it anyway, as on older versions.
/// </summary>
[HarmonyPatch(typeof(DoorVariant), nameof(DoorVariant.ServerInteract))]
public static class DoorVariantServerInteractPatch
{
    public static bool Prefix(DoorVariant __instance, ReferenceHub ply, byte colliderId)
    {
        if (!Mirror.NetworkServer.active || ply == null || __instance == null)
        {
            return true;
        }

        PlayerWrapper player = PlayerWrapper.Get(ply.gameObject);
        DoorWrapper door = DoorWrapper.Get(__instance);
        if (player == null || door == null)
        {
            return true;
        }

        bool canOpen = __instance.RequiredPermissions.CheckPermissions(ply, __instance, out PermissionUsed callback);
        bool pluginRequestSent = false;
        bool locked = __instance.ActiveLocks > 0 && !__instance.TryResolveLock(ply, out pluginRequestSent);
        if (locked)
        {
            canOpen = false;
        }
        else
        {
            if (!__instance.AllowInteracting(ply, colliderId))
            {
                return false;
            }

            if (!pluginRequestSent)
            {
                var labApiInteracting = new global::LabApi.Events.Arguments.PlayerEvents.PlayerInteractingDoorEventArgs(ply, __instance, canOpen);
                global::LabApi.Events.Handlers.PlayerEvents.OnInteractingDoor(labApiInteracting);
                if (!labApiInteracting.IsAllowed)
                {
                    return false;
                }

                canOpen = labApiInteracting.CanOpen;
            }
            else
            {
                canOpen = true;
            }
        }

        // SCP-079's door ability spends energy only when the door state changed.
        if (canOpen && ply.GetRoleId() == RoleTypeId.Scp079 && !Scp.Scp079Events.RaiseInteractingDoor(player, door))
        {
            return false;
        }

        var ev = new InteractingDoorEventArgs(player, door, canOpen);
        PlayerEvents.OnInteractingDoor(ev);
        if (!ev.IsAllowed)
        {
            return false;
        }

        canOpen = ev.CanOpen;
        if (canOpen)
        {
            __instance.NetworkTargetState = !__instance.TargetState;
            __instance._triggerPlayer = ply;
            if (__instance.DoorName != null)
            {
                ServerLogs.AddLog(ServerLogs.Modules.Door, ply.LoggedNameFromRefHub() + " " + (__instance.TargetState ? "opened" : "closed") + " " + __instance.DoorName + ".", ServerLogs.ServerLogType.GameEvent);
            }

            callback?.Invoke(__instance, true);
            PlayerEvents.OnInteractedDoor(new InteractedDoorEventArgs(player, door, __instance.TargetState));
        }
        else if (__instance._remainingDeniedCooldown <= 0f)
        {
            __instance._remainingDeniedCooldown = __instance.DeniedCooldown;
            if (locked)
            {
                __instance.LockBypassDenied(ply, colliderId);
            }
            else
            {
                __instance.PermissionsDenied(ply, colliderId);
                DoorEvents.TriggerAction(__instance, DoorAction.AccessDenied, ply);
            }

            callback?.Invoke(__instance, false);
        }

        global::LabApi.Events.Handlers.PlayerEvents.OnInteractedDoor(new global::LabApi.Events.Arguments.PlayerEvents.PlayerInteractedDoorEventArgs(ply, __instance, canOpen));
        return false;
    }
}
#elif SERVER_GE_10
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
#if SERVER_GE_12
        if (__instance.ActiveLocks > 0 && !ply.serverRoles.BypassMode)
#else
        if (__instance.ActiveLocks > 0)
#endif
        {
            DoorLockMode mode = DoorLockUtils.GetMode((DoorLockReason)__instance.ActiveLocks);
            bool canCloseFlag = (mode & DoorLockMode.CanClose) != 0;
            bool canOpenFlag = (mode & DoorLockMode.CanOpen) != 0;
            bool scpOverrideFlag = (mode & DoorLockMode.ScpOverride) != 0;

#if SERVER_GE_10 && SERVER_LE_11
            bool isScp = ply.characterClassManager.CurRole.team == Team.SCP;
#elif SERVER_GE_12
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
#elif SERVER_GE_12
            canOpen = ply.GetRoleId() == RoleTypeId.Scp079 || __instance.RequiredPermissions.CheckPermissions(ply.inventory.CurInstance, ply);
#endif
        }

        // SCP-079's door command / ability (the only way SCP-079 reaches ServerInteract) spends energy only when the
        // door state changed.
#if SERVER_LE_11
        if (canOpen && ply.characterClassManager.CurClass == RoleType.Scp079
#else
        if (canOpen && ply.GetRoleId() == RoleTypeId.Scp079
#endif
            && !Scp.Scp079Events.RaiseInteractingDoor(player, door))
        {
            return false;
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

#if SERVER_LE_9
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
#if SERVER_GE_7 && SERVER_LE_8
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
#if SERVER_GE_7 && SERVER_LE_8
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
        var inv = interact.GetComponent<Inventory>();

        if (player.IsBypassModeEnabled)
        {
            canOpen = true;
        }
        else if (!baseDoor.locked)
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
#if SERVER_LE_8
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
#if SERVER_LE_7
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
