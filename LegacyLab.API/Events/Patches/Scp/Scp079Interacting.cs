#if SERVER_GE_8
using System.Collections.Generic;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Scp;

#if SERVER_GE_10
using Interactables.Interobjects.DoorUtils;
#endif

#if SERVER_GE_12
using System.Reflection;
using System.Reflection.Emit;

using LegacyLab.API.Features;
#endif

using UnityEngine;

using DoorWrapper = LegacyLab.API.Features.Wrappers.Door;
using ElevatorWrapper = LegacyLab.API.Features.Wrappers.Elevator;
using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;
using RoomWrapper = LegacyLab.API.Features.Wrappers.Room;
using TeslaGateWrapper = LegacyLab.API.Features.Wrappers.TeslaGate;

namespace LegacyLab.API.Events.Patches.Scp;

internal static class Scp079Events
{
    internal static bool RaiseInteractingDoor(PlayerWrapper scp079, DoorWrapper door)
    {
        if (scp079 == null || door == null)
            return true;

        var ev = new Scp079InteractingDoorEventArgs(scp079, door);
        ScpEvents.OnScp079InteractingDoor(ev);
        return ev.IsAllowed;
    }

    internal static bool RaiseLockingDoor(PlayerWrapper scp079, DoorWrapper door)
    {
        if (scp079 == null || door == null)
            return true;

        var ev = new Scp079LockingDoorEventArgs(scp079, door);
        ScpEvents.OnScp079LockingDoor(ev);
        return ev.IsAllowed;
    }

    internal static bool RaiseInteractingTesla(PlayerWrapper scp079, TeslaGateWrapper teslaGate)
    {
        if (scp079 == null || teslaGate == null)
            return true;

        var ev = new Scp079InteractingTeslaEventArgs(scp079, teslaGate);
        ScpEvents.OnScp079InteractingTesla(ev);
        return ev.IsAllowed;
    }

    internal static bool RaiseInteractingElevator(PlayerWrapper scp079, ElevatorWrapper elevator)
    {
        if (scp079 == null || elevator == null)
            return true;

        var ev = new Scp079InteractingElevatorEventArgs(scp079, elevator);
        ScpEvents.OnScp079InteractingElevator(ev);
        return ev.IsAllowed;
    }

    internal static bool RaiseLockingDown(PlayerWrapper scp079, RoomWrapper room)
    {
        if (scp079 == null)
            return true;

        var ev = new Scp079LockingDownEventArgs(scp079, room);
        ScpEvents.OnScp079LockingDown(ev);
        return ev.IsAllowed;
    }

    internal static bool RaiseUsingSpeaker(PlayerWrapper scp079, RoomWrapper room)
    {
        if (scp079 == null)
            return true;

        var ev = new Scp079UsingSpeakerEventArgs(scp079, room);
        ScpEvents.OnScp079UsingSpeaker(ev);
        return ev.IsAllowed;
    }
}

#if SERVER_LE_11
/// <summary>
/// The SCP-079 whose interaction command is being processed (v8-v11). Door and elevator events are raised from the
/// game methods the command calls (Door.ChangeState079 / DoorVariant.ServerInteract, Lift.UseLift), so the game's own
/// checks before and inside them stay authoritative.
/// </summary>
internal static class Scp079InteractContext
{
    internal static Scp079PlayerScript Current { get; set; }
}

// v8-v11: every SCP-079 interaction is one command (v8-v10: "ACTION:args" string, v11: Command079 enum); the body is in
// CmdInteract (v8), CallCmdInteract (v9-v10) or UserCode_CmdInteract (v11). Door lock, speaker, tesla and lockdown spend
// energy around the action itself, so their checks are replayed here (except the rate limit) and a cancelled event
// skips the whole command.
#if SERVER_IS_8
[HarmonyPatch(typeof(Scp079PlayerScript), nameof(Scp079PlayerScript.CmdInteract))]
#elif SERVER_LE_10
[HarmonyPatch(typeof(Scp079PlayerScript), nameof(Scp079PlayerScript.CallCmdInteract))]
#else
[HarmonyPatch(typeof(Scp079PlayerScript), nameof(Scp079PlayerScript.UserCode_CmdInteract))]
#endif
public static class Scp079InteractingPatch
{
#if SERVER_LE_10
    public static bool Prefix(Scp079PlayerScript __instance, string command, GameObject target)
#else
    public static bool Prefix(Scp079PlayerScript __instance, Command079 command, GameObject target)
#endif
    {
        Scp079InteractContext.Current = null;
        if (__instance == null || !__instance.iAm079)
            return true;

#if SERVER_LE_10
        if (command == null || !command.Contains(":"))
            return true;

        string action = command.Split(':')[0];
#else
        Command079 action = command;
#endif

        __instance.RefreshCurrentRoom();
#if SERVER_LE_10
        if (!__instance.CheckInteractableLegitness(__instance.currentRoom, __instance.currentZone, target, true))
#else
        if (!__instance.CheckInteractableLegitness(__instance.CurrentRoom, target, true))
#endif
        {
            return true;
        }

        Scp079InteractContext.Current = __instance;
        PlayerWrapper player = PlayerWrapper.Get(__instance.gameObject);
        if (player == null)
            return true;

        switch (action)
        {
#if SERVER_LE_10
            case "DOORLOCK":
#else
            case Command079.Doorlock:
#endif
                return !CanLockDoor(__instance, target, out DoorWrapper door) || Scp079Events.RaiseLockingDoor(player, door);

#if SERVER_LE_10
            case "SPEAKER":
#else
            case Command079.Speaker:
#endif
                return !CanUseSpeaker(__instance) || Scp079Events.RaiseUsingSpeaker(player, GetRoom(__instance));

#if SERVER_LE_10
            case "TESLA":
#else
            case Command079.Tesla:
#endif
                return !CanUseTesla(__instance, out global::TeslaGate tesla) || Scp079Events.RaiseInteractingTesla(player, TeslaGateWrapper.Get(tesla));

#if SERVER_LE_10
            case "LOCKDOWN":
#else
            case Command079.Lockdown:
#endif
                return !CanLockdown(__instance) || Scp079Events.RaiseLockingDown(player, GetRoom(__instance));
        }

        return true;
    }

    public static void Postfix()
    {
        Scp079InteractContext.Current = null;
    }

    private static bool WarheadInProgress()
    {
#if SERVER_IS_8
        return AlphaWarheadController.host != null && AlphaWarheadController.host.inProgress;
#else
        return AlphaWarheadController.Host != null && AlphaWarheadController.Host.inProgress;
#endif
    }

    private static float Cost(Scp079PlayerScript scp, string label) => scp.GetManaFromLabel(label, scp.abilities);

    private static RoomWrapper GetRoom(Scp079PlayerScript scp)
    {
        return scp.currentCamera != null ? RoomWrapper.GetByPosition(scp.currentCamera.transform.position) : null;
    }

#if SERVER_LE_10
    private static string RoomPath(Scp079PlayerScript scp) => scp.currentZone + "/" + scp.currentRoom;
#else
    private static string RoomPath(Scp079PlayerScript scp) => scp.CurrentRoom.transform.parent.name + "/" + scp.CurrentRoom.name;
#endif

#if SERVER_LE_9
    private static readonly System.Reflection.FieldInfo CheckpointWarningField = AccessTools.Field(typeof(global::Door), "sound_checkpointWarning");
#endif

    private static bool CanLockDoor(Scp079PlayerScript scp, GameObject target, out DoorWrapper wrapper)
    {
        wrapper = null;
        if (WarheadInProgress() || target == null)
            return false;

#if SERVER_LE_9
        // Checkpoints (they have a warning sound) cannot be locked. The field is read by reflection: its AudioClip type
        // lives in UnityEngine.AudioModule, which is not referenced.
        global::Door door = target.GetComponent<global::Door>();
        if (door == null || (CheckpointWarningField?.GetValue(door) is UnityEngine.Object warning && warning != null))
            return false;

#if SERVER_IS_8
        float cost = 15f;
#else
        float cost = Cost(scp, "Door Lock Minimum");
#endif
        if (cost > scp.Mana || door.locked)
            return false;
#else
        if (!target.TryGetComponent(out DoorVariant door))
            return false;

        List<string> blacklist = global::GameCore.ConfigFile.ServerConfig.GetStringList("scp079_door_blacklist");
        if (blacklist != null && blacklist.Count > 0 && door.TryGetComponent(out DoorNametagExtension nametag) && blacklist.Contains(nametag.GetName))
            return false;

#if SERVER_IS_11
        DoorLockMode mode = DoorLockUtils.GetMode((DoorLockReason)door.ActiveLocks);
        if ((mode & (DoorLockMode.CanOpen | DoorLockMode.CanClose | DoorLockMode.ScpOverride)) == 0)
            return false;
#endif

        // Already locked by SCP-079: the command unlocks it instead.
        if ((((DoorLockReason)door.ActiveLocks) & DoorLockReason.Regular079) != 0)
            return false;

        if (Cost(scp, "Door Lock Minimum") > scp.Mana)
            return false;
#endif

        wrapper = DoorWrapper.Get(door);
        return wrapper != null;
    }

    private static bool CanUseSpeaker(Scp079PlayerScript scp)
    {
#if SERVER_IS_11
        if (scp.CurrentRoom == null)
            return false;
#endif

        return Cost(scp, "Speaker Start") * 1.5f <= scp.Mana && GameObject.Find(RoomPath(scp) + "/Scp079Speaker") != null;
    }

    private static bool CanUseTesla(Scp079PlayerScript scp, out global::TeslaGate tesla)
    {
        tesla = null;
        if (Cost(scp, "Tesla Gate Burst") > scp.Mana)
            return false;

#if SERVER_LE_10
        GameObject gate = GameObject.Find(RoomPath(scp) + "/Gate");
        if (gate != null)
            tesla = gate.GetComponent<global::TeslaGate>();

        return tesla != null;
#else
        if (scp.CurrentRoom == null)
            return false;

        tesla = scp.CurrentRoom.GetComponentInChildren<global::TeslaGate>();
        return tesla != null && tesla.InactiveTime <= 0f;
#endif
    }

    private static bool CanLockdown(Scp079PlayerScript scp)
    {
        if (WarheadInProgress() || Cost(scp, "Room Lockdown") > scp.Mana)
            return false;

#if SERVER_LE_10
        if (scp.currentCamera == null || GameObject.Find(RoomPath(scp)) == null)
            return false;

        List<Scp079Interactable> interactables = new();
        foreach (Scp079Interactable interactable in Interface079.singleton.allInteractables)
        {
            if (interactable == null || interactables.Contains(interactable))
                continue;

            foreach (Scp079Interactable.ZoneAndRoom zoneAndRoom in interactable.currentZonesAndRooms)
            {
                if (zoneAndRoom.currentRoom == scp.currentRoom && zoneAndRoom.currentZone == scp.currentZone
                    && interactable.transform.position.y - 100f < scp.currentCamera.transform.position.y)
                {
                    interactables.Add(interactable);
                    break;
                }
            }
        }

        bool hasIcon = false;
        foreach (Scp079Interactable interactable in interactables)
        {
            if (interactable.type == Scp079Interactable.InteractableType.Lockdown)
                hasIcon = true;
            else if (interactable.type == Scp079Interactable.InteractableType.Door && IsDestroyed(interactable))
                return false;
        }

#if SERVER_LE_9
        if (interactables.Count == 0 || !hasIcon)
            return false;

        // The game stops (half way) at the first door that is locked or still in a previous lockdown.
        foreach (Scp079Interactable interactable in interactables)
        {
            if (interactable.type != Scp079Interactable.InteractableType.Door)
                continue;

            global::Door door = interactable.GetComponent<global::Door>();
            if (door != null && (door.locked || door.scp079Lockdown > -2.5f))
                return false;
        }

        return true;
#else
        return interactables.Count > 0 && hasIcon && scp._scheduledUnlocks.Count == 0;
#endif
#else
        if (scp.CurrentRoom == null || !Scp079Interactable.InteractablesByRoomId.TryGetValue(scp.CurrentRoom.UniqueId, out var interactables))
            return false;

        foreach (Scp079Interactable interactable in interactables)
        {
            if (interactable != null && interactable.type == Scp079Interactable.InteractableType.Door && IsDestroyed(interactable))
                return false;
        }

        return scp.CurrentLDCooldown <= 0f;
#endif
    }

    private static bool IsDestroyed(Scp079Interactable interactable)
    {
#if SERVER_LE_9
        global::Door door = interactable.GetComponent<global::Door>();
        return door != null && door.destroyed;
#else
        return interactable.TryGetComponent(out DoorVariant door) && door is IDamageableDoor damageable && damageable.IsDestroyed;
#endif
    }
}

#if SERVER_LE_9
// v8-v9: Door.ChangeState079 is only called by SCP-079's door command, after its energy check (energy is spent only
// when it returns true). v10+ go through DoorVariant.ServerInteract (InteractingDoor.cs).
[HarmonyPatch(typeof(global::Door), nameof(global::Door.ChangeState079))]
public static class Scp079InteractingDoorPatch
{
    public static bool Prefix(global::Door __instance, ref bool __result)
    {
        Scp079PlayerScript scp = Scp079InteractContext.Current;
        if (scp == null || __instance == null)
            return true;

        // The game's own conditions: the door would not move anyway.
        if (__instance.curCooldown >= 0f || __instance.moving.moving || __instance._deniedInProgress
            || (__instance.permissionLevel != "UNACCESSIBLE" && (__instance.commandlock | __instance.lockdown | __instance.warheadlock | __instance.decontlock)))
        {
            return true;
        }

        if (Scp079Events.RaiseInteractingDoor(PlayerWrapper.Get(scp.gameObject), DoorWrapper.Get(__instance)))
            return true;

        __result = false;
        return false;
    }
}
#endif
#else
// v12+: every SCP-079 ability is a subroutine; door locking, tesla and lockdown raise an NW event right before acting,
// and the LegacyLab events are chained after it. Door toggling goes through DoorVariant.ServerInteract
// (InteractingDoor.cs); the elevator call to ElevatorManager.TrySetDestination is wrapped.
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp079.Scp079DoorLockChanger), nameof(global::PlayerRoles.PlayableScps.Scp079.Scp079DoorLockChanger.ServerProcessCmd))]
public static class Scp079LockingDoorPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        // The first ExecuteEvent is Scp079LockDoor (v12 also has Scp079UnlockDoor after it).
        return ScpTranspilers.ChainAfterExecuteEvent(instructions, AccessTools.Method(typeof(Scp079LockingDoorPatch), nameof(OnLocking)), "Scp079LockingDoor", OpCodes.Ldarg_0);
    }

    public static bool OnLocking(bool allowed, global::PlayerRoles.PlayableScps.Scp079.Scp079DoorLockChanger ability)
    {
        return allowed && Scp079Events.RaiseLockingDoor(PlayerWrapper.Get(ability.Owner), DoorWrapper.Get(ability.LastDoor));
    }
}

[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp079.Scp079TeslaAbility), nameof(global::PlayerRoles.PlayableScps.Scp079.Scp079TeslaAbility.ServerProcessCmd))]
public static class Scp079InteractingTeslaPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return ScpTranspilers.ChainAfterExecuteEvent(instructions, AccessTools.Method(typeof(Scp079InteractingTeslaPatch), nameof(OnUsing)), "Scp079InteractingTesla", OpCodes.Ldarg_0);
    }

    public static bool OnUsing(bool allowed, global::PlayerRoles.PlayableScps.Scp079.Scp079TeslaAbility ability)
    {
        if (!allowed)
            return false;

        // Same lookup as the game: the tesla gate in the current camera's room.
        Vector3 camera = ability.CurrentCamSync.CurrentCamera.Position;
        global::TeslaGate tesla = null;
#if SERVER_GE_14
        foreach (global::TeslaGate gate in global::TeslaGate.AllGates)
        {
            if (gate != null && global::MapGeneration.RoomUtils.CompareCoords(camera, gate.transform.position))
            {
#else
        foreach (global::TeslaGate gate in global::TeslaGateController.Singleton.TeslaGates)
        {
            if (gate != null && global::MapGeneration.RoomIdUtils.IsTheSameRoom(camera, gate.transform.position))
            {
#endif
                tesla = gate;
                break;
            }
        }

        return tesla == null || Scp079Events.RaiseInteractingTesla(PlayerWrapper.Get(ability.Owner), TeslaGateWrapper.Get(tesla));
    }
}

[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp079.Scp079LockdownRoomAbility), nameof(global::PlayerRoles.PlayableScps.Scp079.Scp079LockdownRoomAbility.ServerProcessCmd))]
public static class Scp079LockingDownPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return ScpTranspilers.ChainAfterExecuteEvent(instructions, AccessTools.Method(typeof(Scp079LockingDownPatch), nameof(OnLockingDown)), "Scp079LockingDown", OpCodes.Ldarg_0);
    }

    public static bool OnLockingDown(bool allowed, global::PlayerRoles.PlayableScps.Scp079.Scp079LockdownRoomAbility ability)
    {
        if (!allowed)
            return false;

        RoomWrapper room = RoomWrapper.GetByPosition(ability.CurrentCamSync.CurrentCamera.Position);
        return Scp079Events.RaiseLockingDown(PlayerWrapper.Get(ability.Owner), room);
    }
}

#if SERVER_GE_14
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp079.Scp079ElevatorStateChanger), nameof(global::PlayerRoles.PlayableScps.Scp079.Scp079ElevatorStateChanger.ServerProcessCmd))]
public static class Scp079InteractingElevatorPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> codes = new(instructions);

        int call = codes.FindIndex(code =>
            code.opcode == OpCodes.Call
            && code.operand is MethodInfo method
            && method.Name == nameof(global::Interactables.Interobjects.ElevatorChamber.TryGetChamber)
            && method.DeclaringType == typeof(global::Interactables.Interobjects.ElevatorChamber));

        if (call < 0)
        {
            ConsoleLogger.Error("[HarmonyPatch] Failed to patch the Scp079InteractingElevator SCP event.");
            return codes;
        }

        // ElevatorChamber.TryGetChamber(group, out chamber) -> TryGetChamber(group, out chamber, this)
        codes[call] = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Scp079InteractingElevatorPatch), nameof(TryGetChamber)));
        codes.Insert(call, new CodeInstruction(OpCodes.Ldarg_0));
        return codes;
    }

    /// <summary>
    /// Runs the game's own checks first, so the event fires only when SCP-079 would really move the elevator;
    /// returning <see langword="false"/> makes the game stop before taking the aux power.
    /// </summary>
    public static bool TryGetChamber(global::Interactables.Interobjects.ElevatorGroup group, out global::Interactables.Interobjects.ElevatorChamber chamber, global::PlayerRoles.PlayableScps.Scp079.Scp079ElevatorStateChanger ability)
    {
        if (!global::Interactables.Interobjects.ElevatorChamber.TryGetChamber(group, out chamber) || !chamber.IsReadyForUserInput)
            return chamber != null;

        List<global::Interactables.Interobjects.ElevatorDoor> doors = global::Interactables.Interobjects.ElevatorDoor.GetDoorsForGroup(group);
        bool anyUnlocked = false;
        bool inCurrentRoom = false;
        global::MapGeneration.RoomIdentifier curRoom = ability.CurrentCamSync.CurrentCamera.Room;
        foreach (global::Interactables.Interobjects.ElevatorDoor door in doors)
        {
            if (door.ActiveLocks == 0)
                anyUnlocked = true;

            foreach (global::MapGeneration.RoomIdentifier room in door.Rooms)
            {
                if (room == curRoom)
                    inCurrentRoom = true;
            }
        }

        if (!anyUnlocked || !inCurrentRoom)
            return true;

        return Scp079Events.RaiseInteractingElevator(PlayerWrapper.Get(ability.Owner), ElevatorWrapper.Get(chamber));
    }
}
#else
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp079.Scp079ElevatorStateChanger), nameof(global::PlayerRoles.PlayableScps.Scp079.Scp079ElevatorStateChanger.ServerProcessCmd))]
public static class Scp079InteractingElevatorPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> codes = new(instructions);

        int call = codes.FindIndex(code =>
            code.opcode == OpCodes.Call
            && code.operand is MethodInfo method
            && method.Name == nameof(global::Interactables.Interobjects.ElevatorManager.TrySetDestination)
            && method.DeclaringType == typeof(global::Interactables.Interobjects.ElevatorManager));

        if (call < 0)
        {
            ConsoleLogger.Error("[HarmonyPatch] Failed to patch the Scp079InteractingElevator SCP event.");
            return codes;
        }

        // TrySetDestination(group, lvl, force) -> TrySetDestination(group, lvl, force, this)
        codes[call] = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Scp079InteractingElevatorPatch), nameof(TrySetDestination)));
        codes.Insert(call, new CodeInstruction(OpCodes.Ldarg_0));
        return codes;
    }

    public static bool TrySetDestination(global::Interactables.Interobjects.ElevatorManager.ElevatorGroup group, int lvl, bool force, global::PlayerRoles.PlayableScps.Scp079.Scp079ElevatorStateChanger ability)
    {
        if (global::Interactables.Interobjects.ElevatorManager.SpawnedChambers.TryGetValue(group, out global::Interactables.Interobjects.ElevatorChamber chamber)
            && chamber != null
            && !Scp079Events.RaiseInteractingElevator(PlayerWrapper.Get(ability.Owner), ElevatorWrapper.Get(chamber)))
        {
            return false;
        }

        return global::Interactables.Interobjects.ElevatorManager.TrySetDestination(group, lvl, force);
    }
}
#endif
#endif
#endif
