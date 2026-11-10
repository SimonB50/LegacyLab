using System;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Player;

using UnityEngine;

#if SERVER_LE_8
using UnityEngine.Networking;
#else
using Mirror;
#endif

#if SERVER_GE_11
using InventorySystem;
using InventorySystem.Disarming;
#endif

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Player;

/// <summary>
/// Raises the handcuff events and tracks the context the game changes the handcuff state in.
/// </summary>
internal static class HandcuffEvents
{
    [ThreadStatic]
    private static bool _inCommand;

    [ThreadStatic]
    private static bool _blocked;

    /// <summary>
    /// Gets or sets a value indicating whether the state is changed by a player's request (v5-v8 CmdTarget, v11+
    /// disarm message) or, on v9-v10, by the periodic automatic release check.
    /// </summary>
    internal static bool InCommand
    {
        get => _inCommand;
        set => _inCommand = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether a plugin blocked the handcuffing done by the current command.
    /// </summary>
    internal static bool Blocked
    {
        get => _blocked;
        set => _blocked = value;
    }

    /// <returns>Whether the game may apply the change.</returns>
    internal static bool OnChange(PlayerWrapper target, PlayerWrapper oldCuffer, bool wasCuffed, PlayerWrapper newCuffer, bool isCuffing, bool isAutomatic)
    {
        if (target == null)
            return true;

        if (wasCuffed)
        {
            var uncuffing = new PlayerUncuffingEventArgs(target, oldCuffer, isAutomatic);
            PlayerEvents.OnPlayerUncuffing(uncuffing);
            if (!uncuffing.IsAllowed && !isAutomatic)
                return false;
        }

        if (isCuffing)
        {
            var handcuffing = new PlayerHandcuffingEventArgs(newCuffer, target);
            PlayerEvents.OnPlayerHandcuffing(handcuffing);
            if (!handcuffing.IsAllowed)
            {
                Blocked = true;
                return false;
            }
        }

        return true;
    }
}

#if SERVER_LE_8
// v5-v8: the cuffer's Handcuffs.cuffTarget holds the handcuffed player. CmdTarget sets it and then drops the target's
// inventory; CmdResetTarget (another player freeing them) clears it. There is no automatic release.
[HarmonyPatch(typeof(Handcuffs), nameof(Handcuffs.NetworkcuffTarget), MethodType.Setter)]
public static class HandcuffingPatch
{
    public static bool Prefix(Handcuffs __instance, GameObject value)
    {
        if (!NetworkServer.active || __instance == null)
            return true;

        GameObject old = __instance.cuffTarget;
        if (old == value)
            return true;

        PlayerWrapper cuffer = PlayerWrapper.Get(__instance.gameObject);
        if (old != null && !HandcuffEvents.OnChange(PlayerWrapper.Get(old), cuffer, true, null, false, false))
            return false;

        return value == null || HandcuffEvents.OnChange(PlayerWrapper.Get(value), null, false, cuffer, true, false);
    }
}

[HarmonyPatch(typeof(Handcuffs), nameof(Handcuffs.CmdTarget))]
public static class HandcuffingCommandPatch
{
    public static void Prefix()
    {
        HandcuffEvents.InCommand = true;
        HandcuffEvents.Blocked = false;
    }

    public static void Finalizer()
    {
        HandcuffEvents.InCommand = false;
        HandcuffEvents.Blocked = false;
    }
}

/// <summary>
/// Keeps the inventory of a player whose handcuffing was blocked (CmdTarget drops it right after setting the target).
/// </summary>
[HarmonyPatch(typeof(Inventory), nameof(Inventory.ServerDropAll))]
public static class HandcuffingDropPatch
{
    public static bool Prefix() => !(HandcuffEvents.InCommand && HandcuffEvents.Blocked);
}
#elif SERVER_LE_10
// v9-v10: the handcuffed player's Handcuffs.CufferId holds the cuffer's player id (-1 = free; Start() sets 0 first,
// which the game then resets, so only ids > 0 count). UpdateCuffedPlayers releases players automatically.
[HarmonyPatch(typeof(Handcuffs), nameof(Handcuffs.NetworkCufferId), MethodType.Setter)]
public static class HandcuffingPatch
{
    public static bool Prefix(Handcuffs __instance, int value)
    {
        if (!NetworkServer.active || __instance == null)
            return true;

        int old = __instance.CufferId;
        bool wasCuffed = old > 0;
        bool isCuffing = value > 0;
        if (old == value || (!wasCuffed && !isCuffing))
            return true;

        return HandcuffEvents.OnChange(
            PlayerWrapper.Get(__instance.gameObject),
            wasCuffed ? PlayerWrapper.Get(old) : null,
            wasCuffed,
            isCuffing ? PlayerWrapper.Get(value) : null,
            isCuffing,
            HandcuffEvents.InCommand);
    }
}

[HarmonyPatch(typeof(Handcuffs), nameof(Handcuffs.UpdateCuffedPlayers))]
public static class HandcuffingAutomaticReleasePatch
{
    public static void Prefix() => HandcuffEvents.InCommand = true;

    public static void Finalizer() => HandcuffEvents.InCommand = false;
}
#else
// v11+: DisarmedPlayers.Entries maps disarmed players to their disarmers (by netId). SetDisarmedStatus changes it, both
// for the disarm message sent by players and for the automatic validation (disarmer died, too far, ...).
[HarmonyPatch(typeof(DisarmedPlayers), nameof(DisarmedPlayers.SetDisarmedStatus))]
public static class HandcuffingPatch
{
    public static bool Prefix(Inventory inv, Inventory disarmer)
    {
        if (!NetworkServer.active || inv == null)
            return true;

        uint oldDisarmer = 0;
        foreach (DisarmedPlayers.DisarmedEntry entry in DisarmedPlayers.Entries)
        {
            if (entry.DisarmedPlayer == inv.netId)
            {
                oldDisarmer = entry.Disarmer;
                break;
            }
        }

        bool wasCuffed = oldDisarmer != 0;
        bool isCuffing = disarmer != null;
        if ((!wasCuffed && !isCuffing) || (wasCuffed && isCuffing && disarmer.netId == oldDisarmer))
            return true;

        PlayerWrapper oldCuffer = wasCuffed && ReferenceHub.TryGetHubNetID(oldDisarmer, out ReferenceHub oldHub) ? PlayerWrapper.Get(oldHub) : null;

        return HandcuffEvents.OnChange(
            PlayerWrapper.Get(inv.gameObject),
            oldCuffer,
            wasCuffed,
            isCuffing ? PlayerWrapper.Get(disarmer.gameObject) : null,
            isCuffing,
            !HandcuffEvents.InCommand);
    }
}

[HarmonyPatch(typeof(DisarmingHandlers), nameof(DisarmingHandlers.ServerProcessDisarmMessage))]
public static class HandcuffingCommandPatch
{
    public static void Prefix() => HandcuffEvents.InCommand = true;

    public static void Finalizer() => HandcuffEvents.InCommand = false;
}
#endif
