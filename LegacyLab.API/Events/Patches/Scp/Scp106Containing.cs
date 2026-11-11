#if SERVER_LE_11
using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Scp;

using UnityEngine;

#if SERVER_GE_10
using System.Collections.Generic;
#endif

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Scp;

// v5-v11: PlayerInteract.CmdContain106 is the femur breaker button (v9-v10: body in CallCmdContain106, v11 in
// UserCode_CmdContain106). The game's checks are replayed (except the rate limit) so only presses that recontain
// SCP-106 are reported. The femur breaker does not exist on v12+.
#if SERVER_LE_8
[HarmonyPatch(typeof(PlayerInteract), "CmdContain106")]
#elif SERVER_LE_10
[HarmonyPatch(typeof(PlayerInteract), nameof(PlayerInteract.CallCmdContain106))]
#else
[HarmonyPatch(typeof(PlayerInteract), nameof(PlayerInteract.UserCode_CmdContain106))]
#endif
public static class Scp106ContainingPatch
{
    public static bool Prefix(PlayerInteract __instance)
    {
        if (__instance == null || !CanContain(__instance))
            return true;

        var ev = new Scp106ContainingEventArgs(PlayerWrapper.Get(__instance.gameObject));
        if (ev.Player == null)
            return true;

        ScpEvents.OnScp106Containing(ev);
        return ev.IsAllowed;
    }

    private static bool CanContain(PlayerInteract interact)
    {
        LureSubjectContainer lure = UnityEngine.Object.FindObjectOfType<LureSubjectContainer>();
        GameObject femurBreaker = GameObject.FindGameObjectWithTag("FemurBreaker");
        if (lure == null || !lure.allowContain || femurBreaker == null)
            return false;

#if SERVER_LE_9
        OneOhSixContainer container = UnityEngine.Object.FindObjectOfType<OneOhSixContainer>();
        if (container == null || container.used)
            return false;
#else
        if (OneOhSixContainer.used)
            return false;
#endif

#if SERVER_LE_6
        CharacterClassManager ccm = interact.ccm;
        global::Team team = ccm.klasy[ccm.curClass].team;
        if ((team == global::Team.SCP && ccm.curClass != 3) || team == global::Team.RIP)
            return false;

        return interact.ChckDis(femurBreaker.transform.position);
#elif SERVER_LE_8
        CharacterClassManager ccm = interact._ccm;
        global::Team team = ccm.klasy[ccm.curClass].team;
        if ((team == global::Team.SCP && ccm.curClass != 3) || team == global::Team.RIP)
            return false;

        if (!interact.ChckDis(femurBreaker.transform.position, 1f))
            return false;

        // The game does nothing when any SCP-106 is in god mode.
        foreach (GameObject player in PlayerManager.singleton.players)
        {
            CharacterClassManager other = player.GetComponent<CharacterClassManager>();
            if (other != null && other.GodMode && other.curClass == 3)
                return false;
        }

        return true;
#elif SERVER_IS_9
        if (interact._hc.CufferId > 0 && !interact.CanDisarmedInteract)
            return false;

        CharacterClassManager ccm = interact._ccm;
        global::Team team = ccm.Classes.SafeGet(ccm.CurClass).team;
        if ((team == global::Team.SCP && ccm.CurClass != global::RoleType.Scp106) || team == global::Team.RIP)
            return false;

        if (!interact.ChckDis(femurBreaker.transform.position))
            return false;

        // The game does nothing when any SCP-106 is in god mode.
        foreach (GameObject player in PlayerManager.players)
        {
            CharacterClassManager other = player.GetComponent<CharacterClassManager>();
            if (other != null && other.GodMode && other.CurClass == global::RoleType.Scp106)
                return false;
        }

        return true;
#else
#if SERVER_IS_10
        if (interact._hc.CufferId > 0 || (interact._hc.ForceCuff && !PlayerInteract.CanDisarmedInteract))
            return false;
#else
        if (interact._hub.interCoordinator.Handcuffed && !PlayerInteract.CanDisarmedInteract)
            return false;
#endif

        CharacterClassManager ccm = interact._ccm;
        global::Team team = ccm.CurRole.team;
        if ((team == global::Team.SCP && ccm.CurClass != global::RoleType.Scp106) || team == global::Team.RIP)
            return false;

        if (!interact.ChckDis(femurBreaker.transform.position))
            return false;

        // The game only recontains SCP-106s that are not in god mode, and does nothing when there is none.
        foreach (KeyValuePair<GameObject, ReferenceHub> pair in ReferenceHub.GetAllHubs())
        {
            CharacterClassManager other = pair.Value.characterClassManager;
            if (other.CurClass == global::RoleType.Scp106 && !other.GodMode)
                return true;
        }

        return false;
#endif
    }
}
#endif
