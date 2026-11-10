#if SERVER_GE_8
using System;

using HarmonyLib;

using LegacyLab.API.Enums;
using LegacyLab.API.Events.EventArgs.Map;
using LegacyLab.API.Events.EventArgs.Player;

using UnityEngine;

#if SERVER_LE_8
using UnityEngine.Networking;
#else
using Mirror;
#endif

#if SERVER_GE_11
using MapGeneration.Distributors;
#endif

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Player;

// SCP-079 generators exist from v8. v8-v10: Generator079.Interact(person, command) (door / tablet / cancel) and
// LateUpdate announces a finished generator with (Call)RpcNotify. v11+: Scp079Generator.ServerInteract(ply, collider)
// (door, lever, cancel button) and the Engaged flag set through ServerSetFlag.
internal static class GeneratorEvents
{
    /// <returns>Whether the interaction may proceed.</returns>
    internal static bool RaiseInteracting(PlayerWrapper player, GeneratorAction action, Vector3 position)
    {
        if (player == null)
            return true;

        var ev = new PlayerInteractingGeneratorEventArgs(player, action, position);
        PlayerEvents.OnInteractingGenerator(ev);
        return ev.IsAllowed;
    }

    internal static void RaiseActivated(Vector3 position) =>
        MapEvents.OnGeneratorActivated(new GeneratorActivatedEventArgs(position));
}

#if SERVER_LE_10
[HarmonyPatch(typeof(Generator079), nameof(Generator079.Interact))]
public static class InteractingGeneratorPatch
{
#if SERVER_LE_9
    public static bool Prefix(Generator079 __instance, GameObject person, string command)
    {
        if (__instance == null || command == null)
            return true;

        GeneratorAction action;
        if (command.StartsWith("EPS_DOOR", StringComparison.Ordinal))
            action = GeneratorAction.Door;
        else if (command.StartsWith("EPS_TABLET", StringComparison.Ordinal))
            action = GeneratorAction.Activate;
        else if (command.StartsWith("EPS_CANCEL", StringComparison.Ordinal))
            action = GeneratorAction.Deactivate;
        else
            return true;
#else
    public static bool Prefix(Generator079 __instance, GameObject person, PlayerInteract.Generator079Operations command)
    {
        if (__instance == null)
            return true;

        GeneratorAction action;
        switch (command)
        {
            case PlayerInteract.Generator079Operations.Door:
                action = GeneratorAction.Door;
                break;
            case PlayerInteract.Generator079Operations.Tablet:
                action = GeneratorAction.Activate;
                break;
            case PlayerInteract.Generator079Operations.Cancel:
                action = GeneratorAction.Deactivate;
                break;
            default:
                return true;
        }
#endif

        return GeneratorEvents.RaiseInteracting(PlayerWrapper.Get(person), action, __instance.transform.position);
    }
}

/// <summary>
/// LateUpdate notifies the clients (and CASSIE) when a generator finished; this only happens on the server.
/// </summary>
#if SERVER_IS_8
[HarmonyPatch(typeof(Generator079), nameof(Generator079.CallRpcNotify))]
#else
[HarmonyPatch(typeof(Generator079), nameof(Generator079.RpcNotify))]
#endif
public static class GeneratorActivatedPatch
{
    public static void Prefix(Generator079 __instance)
    {
        if (NetworkServer.active && __instance != null)
            GeneratorEvents.RaiseActivated(__instance.transform.position);
    }
}
#else
[HarmonyPatch(typeof(Scp079Generator), nameof(Scp079Generator.ServerInteract))]
public static class InteractingGeneratorPatch
{
    public static bool Prefix(Scp079Generator __instance, ReferenceHub ply, byte colliderId)
    {
        if (__instance == null)
            return true;

        // Same early exits as the game (cooldown, closed door) so only real interactions are reported.
        if (__instance._cooldownStopwatch.IsRunning && __instance._cooldownStopwatch.Elapsed.TotalSeconds < __instance._targetCooldown)
            return true;

        if (colliderId != 0 && !__instance.HasFlag(__instance._flags, Scp079Generator.GeneratorFlags.Open))
            return true;

        GeneratorAction action;
        switch (colliderId)
        {
            case 0:
                action = GeneratorAction.Door;
                break;
            case 1:
                action = __instance.Activating ? GeneratorAction.Deactivate : GeneratorAction.Activate;
                break;
            case 2:
                action = GeneratorAction.Deactivate;
                break;
            default:
                return true;
        }

        return GeneratorEvents.RaiseInteracting(PlayerWrapper.Get(ply), action, __instance.transform.position);
    }
}

[HarmonyPatch(typeof(Scp079Generator), nameof(Scp079Generator.ServerSetFlag))]
public static class GeneratorActivatedPatch
{
    public static void Prefix(Scp079Generator __instance, Scp079Generator.GeneratorFlags flag, bool state)
    {
        if (state && flag == Scp079Generator.GeneratorFlags.Engaged && __instance != null && !__instance.Engaged && NetworkServer.active)
            GeneratorEvents.RaiseActivated(__instance.transform.position);
    }
}
#endif
#endif
