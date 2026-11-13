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

    [ThreadStatic]
    private static bool _automatic;

    /// <summary>
    /// Gets or sets a value indicating whether the current change comes from a command: v5-v8 CmdTarget, v9-v10 the
    /// players' CallCmd* handcuff commands / RA "release", v11+ the RA "disarm" command.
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

    /// <summary>
    /// Gets or sets a value indicating whether the release done by the current command is automatic (v5-v8: the
    /// cuffer's client lost its handcuffs or the target).
    /// </summary>
    internal static bool Automatic
    {
        get => _automatic;
        set => _automatic = value;
    }

#if SERVER_GE_11
    /// <summary>
    /// Finds the DisarmedPlayers entry of a player.
    /// </summary>
    internal static bool TryGetEntry(uint playerNetId, out uint disarmerNetId)
    {
        foreach (DisarmedPlayers.DisarmedEntry entry in DisarmedPlayers.Entries)
        {
            if (entry.DisarmedPlayer == playerNetId)
            {
                disarmerNetId = entry.Disarmer;
                return true;
            }
        }

        disarmerNetId = 0;
        return false;
    }

    internal static PlayerWrapper GetPlayer(uint netId) =>
        netId != 0 && ReferenceHub.TryGetHubNetID(netId, out ReferenceHub hub) ? PlayerWrapper.Get(hub) : null;

#endif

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
// inventory; CmdResetTarget (another player freeing them) clears it. Automatic releases also come through
// CmdTarget(null): the cuffer's own client sends it when it no longer has handcuffs (death, class change, dropped) or
// the target is over 200 m away - the same command as releasing on purpose (aim key), so the server tells them apart
// by checking those conditions.
[HarmonyPatch(typeof(Handcuffs), nameof(Handcuffs.NetworkcuffTarget), MethodType.Setter)]
public static class HandcuffingPatch
{
    [ThreadStatic]
    private static bool _inSetter;

    public static bool Prefix(Handcuffs __instance, GameObject value, out bool __state)
    {
        __state = false;

        // On the server the setter runs the SyncVar hook, which calls the setter again: raise the events only once.
        if (_inSetter || !NetworkServer.active || __instance == null)
            return true;

        GameObject old = __instance.cuffTarget;
        if (old == value)
            return true;

        _inSetter = true;
        __state = true;

        PlayerWrapper cuffer = PlayerWrapper.Get(__instance.gameObject);
        if (old != null && !HandcuffEvents.OnChange(PlayerWrapper.Get(old), cuffer, true, null, false, HandcuffEvents.Automatic))
            return false;

        return value == null || HandcuffEvents.OnChange(PlayerWrapper.Get(value), null, false, cuffer, true, false);
    }

    public static void Finalizer(bool __state)
    {
        if (__state)
            _inSetter = false;
    }
}

[HarmonyPatch(typeof(Handcuffs), nameof(Handcuffs.CmdTarget))]
public static class HandcuffingCommandPatch
{
    // ItemType.Disarmer on v5-v8.
    private const int HandcuffsItemId = 27;

    // The client gives up on a target 200 m away; a little less here, positions on the server lag behind.
    private const float LostDistance = 190f;

    public static void Prefix(Handcuffs __instance, GameObject t)
    {
        HandcuffEvents.InCommand = true;
        HandcuffEvents.Blocked = false;
        HandcuffEvents.Automatic = t == null && __instance != null && IsAutomaticRelease(__instance);
    }

    public static void Finalizer()
    {
        HandcuffEvents.InCommand = false;
        HandcuffEvents.Blocked = false;
        HandcuffEvents.Automatic = false;
    }

    private static bool IsAutomaticRelease(Handcuffs handcuffs)
    {
        GameObject target = handcuffs.cuffTarget;
        if (target == null)
            return false;

        Inventory inventory = handcuffs.GetComponent<Inventory>();
        bool hasHandcuffs = false;
        if (inventory != null)
        {
            foreach (Inventory.SyncItemInfo item in inventory.items)
            {
                if (item.id == HandcuffsItemId)
                {
                    hasHandcuffs = true;
                    break;
                }
            }
        }

        return !hasHandcuffs || Vector3.Distance(handcuffs.transform.position, target.transform.position) > LostDistance;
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
// which the game then resets, so only ids > 0 count). Players change it through the CallCmd* commands below (and
// admins through RA "release" on v10); every other change (UpdateCuffedPlayers every frame, role change in
// ApplyProperties) is the game releasing the player on its own.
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
            !HandcuffEvents.InCommand);
    }
}

/// <summary>
/// Marks the player-requested handcuff changes (rare, rate-limited) instead of hooking the per-frame
/// UpdateCuffedPlayers.
/// </summary>
[HarmonyPatch]
public static class HandcuffingCommandPatch
{
    public static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Handcuffs), nameof(Handcuffs.CallCmdCuffTarget));
        yield return AccessTools.Method(typeof(Handcuffs), nameof(Handcuffs.CallCmdUncuffTarget));
        yield return AccessTools.Method(typeof(Handcuffs), nameof(Handcuffs.CallCmdFreeTeammate));
#if SERVER_IS_10
        yield return AccessTools.Method(typeof(CommandSystem.Commands.ReleaseCommand), nameof(CommandSystem.Commands.ReleaseCommand.Execute));
#endif
    }

    public static void Prefix() => HandcuffEvents.InCommand = true;

    public static void Finalizer() => HandcuffEvents.InCommand = false;
}
#else
// v11+: DisarmedPlayers.Entries maps disarmed players to their disarmers by netId (Disarmer 0 = cuffed by an admin).
// SetDisarmedStatus is only called for requests: the players' disarm message and the RA "release"/"disarm" commands.
// The game's own releases remove entries directly: DisarmedPlayers.Update drops entries failing ValidateEntry
// (disarmer gone/dead/too far, ...) and, on v12+, a role-change handler drops the entry of a player changing role.
[HarmonyPatch(typeof(DisarmedPlayers), nameof(DisarmedPlayers.SetDisarmedStatus))]
public static class HandcuffingPatch
{
    public static bool Prefix(Inventory inv, Inventory disarmer)
    {
        // RA "disarm" clears the status and then adds an admin entry itself: not a real release, so stay silent
        // (blocking it would leave a duplicate entry).
        if (!NetworkServer.active || inv == null || HandcuffEvents.InCommand)
            return true;

        bool wasCuffed = HandcuffEvents.TryGetEntry(inv.netId, out uint oldDisarmer);
        bool isCuffing = disarmer != null;
        if ((!wasCuffed && !isCuffing) || (wasCuffed && isCuffing && disarmer.netId == oldDisarmer))
            return true;

        return HandcuffEvents.OnChange(
            PlayerWrapper.Get(inv.gameObject),
            HandcuffEvents.GetPlayer(oldDisarmer),
            wasCuffed,
            isCuffing ? PlayerWrapper.Get(disarmer.gameObject) : null,
            isCuffing,
            false);
    }
}

[HarmonyPatch(typeof(CommandSystem.Commands.RemoteAdmin.DisarmCommand), nameof(CommandSystem.Commands.RemoteAdmin.DisarmCommand.Execute))]
public static class HandcuffingAdminDisarmPatch
{
    public static void Prefix() => HandcuffEvents.InCommand = true;

    public static void Finalizer() => HandcuffEvents.InCommand = false;
}

/// <summary>
/// Reports the automatic releases done by DisarmedPlayers.Update. Runs per entry per frame, but only does work when
/// the game is about to drop an entry.
/// </summary>
[HarmonyPatch(typeof(DisarmedPlayers), nameof(DisarmedPlayers.ValidateEntry))]
public static class HandcuffingAutomaticReleasePatch
{
    public static void Postfix(DisarmedPlayers.DisarmedEntry entry, bool __result)
    {
        if (__result || !NetworkServer.active)
            return;

        HandcuffEvents.OnChange(HandcuffEvents.GetPlayer(entry.DisarmedPlayer), HandcuffEvents.GetPlayer(entry.Disarmer), true, null, false, true);
    }
}

#if SERVER_GE_12
/// <summary>
/// Reports the release of a handcuffed player changing role (lambda registered in DisarmedPlayers.Init).
/// </summary>
[HarmonyPatch]
public static class HandcuffingRoleChangeReleasePatch
{
    public static System.Reflection.MethodBase TargetMethod()
    {
        Type closure = AccessTools.Inner(typeof(DisarmedPlayers), "<>c");
        return closure == null
            ? null
            : AccessTools.FirstMethod(closure, method =>
            {
                System.Reflection.ParameterInfo[] parameters = method.GetParameters();
                return parameters.Length == 3
                    && parameters[0].ParameterType == typeof(ReferenceHub)
                    && parameters[1].ParameterType == typeof(PlayerRoles.PlayerRoleBase);
            });
    }

    public static void Prefix(ReferenceHub hub, PlayerRoles.PlayerRoleBase prevRole)
    {
        if (!NetworkServer.active || hub == null || !IsInventoryRole(prevRole) || !HandcuffEvents.TryGetEntry(hub.netId, out uint disarmer))
            return;

        HandcuffEvents.OnChange(PlayerWrapper.Get(hub), HandcuffEvents.GetPlayer(disarmer), true, null, false, true);
    }

    // v12 checks HumanRole; v13 generalised it to IInventoryRole.
#if SERVER_IS_12
    private static bool IsInventoryRole(PlayerRoles.PlayerRoleBase role) => role is PlayerRoles.HumanRole;
#else
    private static bool IsInventoryRole(PlayerRoles.PlayerRoleBase role) => role is IInventoryRole;
#endif
}
#endif
#endif
