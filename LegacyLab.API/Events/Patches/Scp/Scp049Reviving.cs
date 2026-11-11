using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Scp;

using UnityEngine;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Scp;

internal static class Scp049RevivingEvents
{
    /// <returns>Whether the revive may proceed.</returns>
    internal static bool Raise(PlayerWrapper scp049, PlayerWrapper target)
    {
        if (scp049 == null || target == null)
            return true;

        var ev = new Scp049RevivingEventArgs(scp049, target);
        ScpEvents.OnScp049Reviving(ev);
        return ev.IsAllowed;
    }
}

#if SERVER_LE_9
// v5-v9: Scp049PlayerScript.CmdRecallPlayer(target, ragdoll) finishes the revive (v9: the body is in CallCmdRecallPlayer).
// The game's checks are replayed so only revives that will happen are reported (v9: except the rate limit).
#if SERVER_LE_8
[HarmonyPatch(typeof(Scp049PlayerScript), "CmdRecallPlayer")]
#else
[HarmonyPatch(typeof(Scp049PlayerScript), nameof(Scp049PlayerScript.CallCmdRecallPlayer))]
#endif
public static class Scp049RevivingPatch
{
    public static bool Prefix(Scp049PlayerScript __instance, GameObject target, GameObject ragdoll)
    {
        if (__instance == null || target == null || ragdoll == null)
            return true;

#if SERVER_GE_8
        if (!__instance._recallInProgressServer || target != __instance._recallObjectServer || __instance._recallProgressServer < 0.85f)
            return true;
#endif

        CharacterClassManager ccm = target.GetComponent<CharacterClassManager>();
        Ragdoll body = ragdoll.GetComponent<Ragdoll>();
        if (body == null || ccm == null)
            return true;

#if SERVER_LE_6
        if (ccm.curClass != 2 || __instance.GetComponent<CharacterClassManager>().curClass != 5 || body.owner.deathCause.tool != "SCP:049")
            return true;
#elif SERVER_LE_8
        if (ccm.curClass != 2 || !__instance.iAm049 || body.owner.deathCause.GetDamageType() != DamageTypes.Scp049)
            return true;
#else
        if (ccm.CurClass != global::RoleType.Spectator || !__instance.iAm049)
            return true;
#endif

        return Scp049RevivingEvents.Raise(PlayerWrapper.Get(__instance.gameObject), PlayerWrapper.Get(target));
    }
}
#elif SERVER_LE_11
// v10-v11: PlayableScps.Scp049.BodyCmd_ByteAndGameObject(2, ragdoll) finishes the revive. The game's checks are
// replayed (except the rate limit).
[HarmonyPatch(typeof(global::PlayableScps.Scp049), nameof(global::PlayableScps.Scp049.BodyCmd_ByteAndGameObject))]
public static class Scp049RevivingPatch
{
    public static bool Prefix(global::PlayableScps.Scp049 __instance, byte num, GameObject go)
    {
        if (num != 2 || __instance == null || go == null)
            return true;

        Ragdoll body = go.GetComponent<Ragdoll>();
        if (body == null)
            return true;

#if SERVER_IS_10
        ReferenceHub target = null;
        foreach (GameObject player in PlayerManager.players)
        {
            ReferenceHub hub = ReferenceHub.GetHub(player);
            if (hub != null && hub.queryProcessor.PlayerId == body.owner.PlayerId)
            {
                target = hub;
                break;
            }
        }

        if (target == null || !__instance._recallInProgressServer || target.gameObject != __instance._recallObjectServer)
            return true;
#else
        ReferenceHub target = body.Info.OwnerHub;
        if (target == null || !__instance._recallInProgressServer || target != __instance._recallHubServer)
            return true;
#endif

        if (__instance._recallProgressServer < 0.85f || target.characterClassManager.CurClass != global::RoleType.Spectator)
            return true;

        return Scp049RevivingEvents.Raise(PlayerWrapper.Get(__instance.Hub), PlayerWrapper.Get(target));
    }
}
#else
// v12+: Scp049ResurrectAbility.ServerComplete turns the body's owner into SCP-049-2 (after the ability's own checks).
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp049.Scp049ResurrectAbility), nameof(global::PlayerRoles.PlayableScps.Scp049.Scp049ResurrectAbility.ServerComplete))]
public static class Scp049RevivingPatch
{
    public static bool Prefix(global::PlayerRoles.PlayableScps.Scp049.Scp049ResurrectAbility __instance)
    {
        if (__instance == null || __instance.CurRagdoll == null)
            return true;

        return Scp049RevivingEvents.Raise(PlayerWrapper.Get(__instance.Owner), PlayerWrapper.Get(__instance.CurRagdoll.Info.OwnerHub));
    }
}
#endif
