using System;

using HarmonyLib;

#if SERVER_IS_12 || SERVER_IS_13
using Interactables.Interobjects;
using Interactables.Interobjects.DoorUtils;
using Mirror;
using PlayerRoles;
#endif
using MistakenLab.API.Events.EventArgs.Player;

using UnityEngine;

using ElevatorWrapper = MistakenLab.API.Features.Wrappers.Elevator;
using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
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
#elif SERVER_IS_9 || SERVER_IS_10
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

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
[HarmonyPatch(typeof(global::Lift), nameof(global::Lift.UseLift))]
public static class InteractingElevatorUseLiftPatch
{
    public static bool Prefix(global::Lift __instance)
    {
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
#elif SERVER_IS_12 || SERVER_IS_13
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
