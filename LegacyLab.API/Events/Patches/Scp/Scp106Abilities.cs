using System.Collections.Generic;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Scp;

using UnityEngine;

#if SERVER_GE_12
using System.Reflection.Emit;
#else
using System.Linq;
#endif

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;
using RoomWrapper = LegacyLab.API.Features.Wrappers.Room;

namespace LegacyLab.API.Events.Patches.Scp;

#if SERVER_LE_11
internal static class Scp106PortalContext
{
    /// <summary>
    /// The SCP-106 whose portal command is being processed. SetPortalPosition is also the portalPosition SyncVar hook,
    /// so only calls made by the command raise the event.
    /// </summary>
    internal static Scp106PlayerScript Creating { get; set; }

#if SERVER_IS_6
    /// <summary>
    /// v6 charges 100 points before creating / using the portal; a cancelled event gives them back.
    /// </summary>
    internal static void Refund(Scp106PlayerScript scp106) => scp106.NetworkultimatePoints = scp106.ultimatePoints + 100f;
#endif
}

// v5-v11: CmdMakePortal raycasts down (UnityEngine.PhysicsModule, not referenced) and calls SetPortalPosition with the
// hit point; the event is raised from SetPortalPosition while the command runs.
#if SERVER_LE_8
[HarmonyPatch(typeof(Scp106PlayerScript), "CmdMakePortal")]
#elif SERVER_LE_10
[HarmonyPatch(typeof(Scp106PlayerScript), nameof(Scp106PlayerScript.CallCmdMakePortal))]
#else
[HarmonyPatch(typeof(Scp106PlayerScript), nameof(Scp106PlayerScript.UserCode_CmdMakePortal))]
#endif
public static class Scp106MakePortalCommandPatch
{
    public static void Prefix(Scp106PlayerScript __instance) => Scp106PortalContext.Creating = __instance;

    public static void Postfix() => Scp106PortalContext.Creating = null;
}

[HarmonyPatch(typeof(Scp106PlayerScript), nameof(Scp106PlayerScript.SetPortalPosition))]
public static class Scp106CreatingPortalPatch
{
    public static bool Prefix(Scp106PlayerScript __instance, Vector3 pos)
    {
        if (__instance == null || Scp106PortalContext.Creating != __instance)
            return true;

        PlayerWrapper player = PlayerWrapper.Get(__instance.gameObject);
        if (player == null)
            return true;

        var ev = new Scp106CreatingPortalEventArgs(player, pos.x, pos.y, pos.z);
        ScpEvents.OnScp106CreatingPortal(ev);
        if (ev.IsAllowed)
            return true;

#if SERVER_IS_6
        Scp106PortalContext.Refund(__instance);
#endif
        return false;
    }
}

#if SERVER_GE_6
// v6-v11: CmdUsePortal checks the portal and starts the server-side _DoTeleportAnimation coroutine (only caller).
[HarmonyPatch(typeof(Scp106PlayerScript), nameof(Scp106PlayerScript._DoTeleportAnimation))]
public static class Scp106TeleportingPatch
{
    public static bool Prefix(Scp106PlayerScript __instance, ref IEnumerator<float> __result)
    {
        if (__instance == null)
            return true;

        PlayerWrapper player = PlayerWrapper.Get(__instance.gameObject);
        if (player == null)
            return true;

        Vector3 portal = __instance.portalPosition;
        var ev = new Scp106TeleportingEventArgs(player, portal.x, portal.y, portal.z);
        ScpEvents.OnScp106Teleporting(ev);
        if (ev.IsAllowed)
            return true;

#if SERVER_IS_6
        Scp106PortalContext.Refund(__instance);
#endif
        __result = Enumerable.Empty<float>().GetEnumerator();
        return false;
    }
}
#endif
#elif SERVER_GE_14
// v14+: the Hunter's Atlas validates the destination and raises LabAPI's UsingHunterAtlas; that call is wrapped and
// the event runs only when LabAPI allowed it (with LabAPI's possibly changed destination).
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp106.Scp106HuntersAtlasAbility), nameof(global::PlayerRoles.PlayableScps.Scp106.Scp106HuntersAtlasAbility.ServerProcessCmd))]
public static class Scp106UsingHuntersAtlasPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return ScpTranspilers.ReplaceCalls(
            instructions,
            method => method.Name == nameof(global::LabApi.Events.Handlers.Scp106Events.OnUsingHunterAtlas) && method.DeclaringType == typeof(global::LabApi.Events.Handlers.Scp106Events),
            AccessTools.Method(typeof(Scp106UsingHuntersAtlasPatch), nameof(OnUsingHunterAtlas)),
            "Scp106UsingHuntersAtlas");
    }

    public static void OnUsingHunterAtlas(global::LabApi.Events.Arguments.Scp106Events.Scp106UsingHunterAtlasEventArgs args)
    {
        global::LabApi.Events.Handlers.Scp106Events.OnUsingHunterAtlas(args);
        if (!args.IsAllowed)
            return;

        PlayerWrapper player = PlayerWrapper.Get(args.Player?.ReferenceHub);
        if (player == null)
            return;

        Vector3 destination = args.DestinationPosition;
        var ev = new Scp106UsingHuntersAtlasEventArgs(player, destination.x, destination.y, destination.z, RoomWrapper.GetByPosition(destination));
        ScpEvents.OnScp106UsingHuntersAtlas(ev);
        args.IsAllowed = ev.IsAllowed;
    }
}

// v14+: Scp106StalkAbility.ServerSetStalk switches the stalk; entering it (stalkActive = true) is reported.
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp106.Scp106StalkAbility), nameof(global::PlayerRoles.PlayableScps.Scp106.Scp106StalkAbility.ServerSetStalk))]
public static class Scp106StalkingPatch
{
    public static bool Prefix(global::PlayerRoles.PlayableScps.Scp106.Scp106StalkAbility __instance, bool stalkActive)
    {
        if (!stalkActive || __instance.StalkActive)
            return true;

        PlayerWrapper player = PlayerWrapper.Get(__instance.Owner);
        if (player == null)
            return true;

        var ev = new Scp106StalkingEventArgs(player);
        ScpEvents.OnScp106Stalking(ev);
        return ev.IsAllowed;
    }
}
#else
// v12-v13: the Hunter's Atlas validates the destination and calls SetSubmerged(true); the call is wrapped.
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp106.Scp106HuntersAtlasAbility), nameof(global::PlayerRoles.PlayableScps.Scp106.Scp106HuntersAtlasAbility.ServerProcessCmd))]
public static class Scp106UsingHuntersAtlasPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return ScpTranspilers.ReplaceCalls(
            instructions,
            method => method.Name == "SetSubmerged",
            AccessTools.Method(typeof(Scp106UsingHuntersAtlasPatch), nameof(SetSubmerged)),
            "Scp106UsingHuntersAtlas");
    }

    public static void SetSubmerged(global::PlayerRoles.PlayableScps.Scp106.Scp106HuntersAtlasAbility ability, bool value)
    {
        if (value)
        {
            PlayerWrapper player = PlayerWrapper.Get(ability.Owner);
            if (player != null)
            {
                Vector3 destination = ability._syncPos;
                var ev = new Scp106UsingHuntersAtlasEventArgs(player, destination.x, destination.y, destination.z, RoomWrapper.GetByPosition(destination));
                ScpEvents.OnScp106UsingHuntersAtlas(ev);
                if (!ev.IsAllowed)
                    return;
            }
        }

        ability.SetSubmerged(value);
    }
}

// v12+: Scp106StalkAbility toggles IsActive; entering the stalk (IsActive = true) is reported.
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp106.Scp106StalkAbility), nameof(global::PlayerRoles.PlayableScps.Scp106.Scp106StalkAbility.ServerProcessCmd))]
public static class Scp106StalkingPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return ScpTranspilers.ReplaceCalls(
            instructions,
            method => method.Name == "set_IsActive",
            AccessTools.Method(typeof(Scp106StalkingPatch), nameof(SetActive)),
            "Scp106Stalking");
    }

    public static void SetActive(global::PlayerRoles.PlayableScps.Scp106.Scp106StalkAbility ability, bool value)
    {
        if (value)
        {
            PlayerWrapper player = PlayerWrapper.Get(ability.Owner);
            if (player != null)
            {
                var ev = new Scp106StalkingEventArgs(player);
                ScpEvents.OnScp106Stalking(ev);
                if (!ev.IsAllowed)
                    return;
            }
        }

        ability.IsActive = value;
    }
}
#endif
