using System;

using HarmonyLib;

#if SERVER_GE_12
using Interactables.Interobjects;
using Interactables.Interobjects.DoorUtils;
using Mirror;
using PlayerRoles;
#endif
using LegacyLab.API.Events.EventArgs.Player;

using UnityEngine;

using ElevatorWrapper = LegacyLab.API.Features.Wrappers.Elevator;
using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Player;

#if SERVER_LE_8
[HarmonyPatch(typeof(global::PlayerInteract), "CmdUseElevator")]
public static class InteractingElevatorCommandPatch
{
    public static void Prefix(global::PlayerInteract __instance)
    {
        InteractingElevatorContext.CurrentPlayer = __instance != null ? PlayerWrapper.Get(__instance.gameObject) : null;
    }

    public static void Postfix()
    {
        InteractingElevatorContext.CurrentPlayer = null;
    }
}
#elif SERVER_GE_9 && SERVER_LE_10
[HarmonyPatch(typeof(global::PlayerInteract), nameof(global::PlayerInteract.CallCmdUseElevator))]
public static class InteractingElevatorCommandPatch
{
    public static void Prefix(global::PlayerInteract __instance)
    {
        InteractingElevatorContext.CurrentPlayer = __instance != null ? PlayerWrapper.Get(__instance.gameObject) : null;
    }

    public static void Postfix()
    {
        InteractingElevatorContext.CurrentPlayer = null;
    }
}
#elif SERVER_IS_11
[HarmonyPatch(typeof(global::PlayerInteract), "UserCode_CmdUseElevator")]
public static class InteractingElevatorCommandPatch
{
    public static void Prefix(global::PlayerInteract __instance)
    {
        InteractingElevatorContext.CurrentPlayer = __instance != null ? PlayerWrapper.Get(__instance.gameObject) : null;
    }

    public static void Postfix()
    {
        InteractingElevatorContext.CurrentPlayer = null;
    }
}
#endif

#if SERVER_LE_11
[HarmonyPatch(typeof(global::Lift), nameof(global::Lift.UseLift))]
public static class InteractingElevatorUseLiftPatch
{
    public static bool Prefix(global::Lift __instance)
    {
#if SERVER_GE_8
        // SCP-079's elevator command (v8-v11) calls UseLift after its energy check; energy is spent only when it returns true.
        Scp079PlayerScript scp079 = Scp.Scp079InteractContext.Current;
        if (scp079 != null && __instance != null)
            return Scp.Scp079Events.RaiseInteractingElevator(PlayerWrapper.Get(scp079.gameObject), ElevatorWrapper.Get(__instance));
#endif

        PlayerWrapper player = InteractingElevatorContext.CurrentPlayer;
        if (player == null || __instance == null)
            return true;

        ElevatorWrapper elevator = ElevatorWrapper.Get(__instance);
        if (elevator == null)
            return true;

        var ev = new InteractingElevatorEventArgs(player, elevator, true);
        PlayerEvents.OnInteractingElevator(ev);
        if (!ev.IsAllowed)
            return false;

        PlayerEvents.OnInteractedElevator(new InteractedElevatorEventArgs(player, elevator));
        return true;
    }
}

internal static class InteractingElevatorContext
{
    [ThreadStatic]
    private static PlayerWrapper currentPlayer;

    internal static PlayerWrapper CurrentPlayer
    {
        get => currentPlayer;
        set => currentPlayer = value;
    }
}
#elif SERVER_GE_14
/// <summary>
/// Replaces <see cref="ElevatorChamber.ServerInteract"/> (the vanilla logic, LabAPI events included, is copied) to
/// raise <c>InteractingElevator</c> (cancellable) and <c>InteractedElevator</c>.
/// </summary>
[HarmonyPatch(typeof(ElevatorChamber), nameof(ElevatorChamber.ServerInteract))]
public static class InteractingElevatorPatch
{
    public static bool Prefix(ElevatorChamber __instance, ReferenceHub ply, byte colliderId)
    {
        if (__instance == null || ply == null)
            return true;

        bool isAllowed = __instance.IsReadyForUserInput && __instance.DestinationDoor.ActiveLocks == 0;

        ElevatorPanel panel = null;
        foreach (ElevatorPanel candidate in ElevatorPanel.AllPanels)
        {
            if (candidate.AssignedChamber == __instance && candidate.ColliderId == colliderId)
            {
                panel = candidate;
                break;
            }
        }

        if (panel == null)
            return true;

        PlayerWrapper player = PlayerWrapper.Get(ply.gameObject);
        ElevatorWrapper elevator = ElevatorWrapper.Get(__instance);
        if (isAllowed && player != null && elevator != null)
        {
            var ev = new InteractingElevatorEventArgs(player, elevator, true);
            PlayerEvents.OnInteractingElevator(ev);
            isAllowed = ev.IsAllowed;
        }

        var labApiInteracting = new global::LabApi.Events.Arguments.PlayerEvents.PlayerInteractingElevatorEventArgs(ply, __instance, panel)
        {
            IsAllowed = isAllowed,
        };
        global::LabApi.Events.Handlers.PlayerEvents.OnInteractingElevator(labApiInteracting);
        if (!labApiInteracting.IsAllowed)
            return false;

        __instance.ServerSetDestination(__instance.NextLevel, false);
        global::LabApi.Events.Handlers.PlayerEvents.OnInteractedElevator(new global::LabApi.Events.Arguments.PlayerEvents.PlayerInteractedElevatorEventArgs(ply, __instance, panel));

        if (player != null && elevator != null)
            PlayerEvents.OnInteractedElevator(new InteractedElevatorEventArgs(player, elevator));

        return false;
    }
}
#elif SERVER_GE_12
[HarmonyPatch(typeof(ElevatorManager), "ServerReceiveMessage")]
public static class InteractingElevatorPatch
{
    public static bool Prefix(NetworkConnection conn, ElevatorManager.ElevatorSyncMsg msg)
    {
        if (conn == null || conn.identity == null)
            return true;

        if (!ReferenceHub.TryGetHubNetID(conn.identity.netId, out ReferenceHub referenceHub) || !referenceHub.IsAlive())
            return false;

        msg.Unpack(out ElevatorManager.ElevatorGroup elevatorGroup, out int targetLvl);
        if (!ElevatorManager.SpawnedChambers.TryGetValue(elevatorGroup, out ElevatorChamber elevatorChamber) || elevatorChamber == null)
            return false;

        if (!elevatorChamber.IsReady)
            return false;

        foreach (ElevatorPanel elevatorPanel in elevatorChamber.AllPanels)
        {
            if (elevatorPanel.AssignedChamber.AssignedGroup == elevatorGroup
                && (elevatorPanel.AssignedChamber.ActiveLocks == DoorLockReason.None || referenceHub.serverRoles.BypassMode)
                && elevatorPanel.VerificationRule.ServerCanInteract(referenceHub, elevatorPanel))
            {
                PlayerWrapper player = PlayerWrapper.Get(referenceHub.gameObject);
                ElevatorWrapper elevator = ElevatorWrapper.Get(elevatorChamber);
                if (player != null && elevator != null)
                {
                    var ev = new InteractingElevatorEventArgs(player, elevator, true);
                    PlayerEvents.OnInteractingElevator(ev);
                    if (!ev.IsAllowed)
                        return false;

                    if (ElevatorManager.TrySetDestination(elevatorGroup, targetLvl, false))
                        PlayerEvents.OnInteractedElevator(new InteractedElevatorEventArgs(player, elevator));

                    return false;
                }

                break;
            }
        }

        return false;
    }
}
#endif
