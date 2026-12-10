#if SERVER_IS_8
using System.Linq;
#endif
using System.Reflection;

#if SERVER_GE_9 && SERVER_LE_11
using GameCore;
#endif

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Player;

#if SERVER_GE_10
using Respawning;
#endif

using UnityEngine;

#if SERVER_LE_8
using UnityEngine.Networking;
#else
using Mirror;
#endif

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;
using RoleTypeEnum = LegacyLab.API.Enums.RoleType;

namespace LegacyLab.API.Events.Patches.Player;

[HarmonyPatch]
public static class EscapingPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod()
    {
#if SERVER_LE_8
        return AccessTools.Method(typeof(CharacterClassManager), "CmdRegisterEscape");
#elif SERVER_GE_9 && SERVER_LE_10
        return AccessTools.Method(typeof(CharacterClassManager), nameof(CharacterClassManager.CallCmdRegisterEscape));
#elif SERVER_IS_11
        return AccessTools.Method(typeof(CharacterClassManager), "UserCode_CmdRegisterEscape");
#elif SERVER_GE_12
        return AccessTools.Method(typeof(Escape), "ServerHandlePlayer");
#endif
    }

#if SERVER_LE_8
    [HarmonyPrefix]
    public static bool Prefix(CharacterClassManager __instance)
    {
        if (!NetworkServer.active || __instance == null)
        {
            return true;
        }

        Escape escape = __instance.GetComponent<Escape>();
        if (escape == null || Vector3.Distance(__instance.transform.position, escape.worldPosition) >= (float)(escape.radius * 2))
        {
            return false;
        }

        PlayerWrapper player = PlayerWrapper.Get(__instance.gameObject);
        if (player == null || __instance.curClass < 0 || __instance.curClass >= __instance.klasy.Length)
        {
            return false;
        }

        RoleTypeEnum oldRole = player.RoleType;
        Team team = __instance.klasy[__instance.curClass].team;
        RoleTypeEnum newRole = RoleTypeEnum.None;

#if SERVER_IS_8
        bool isCuffed = PlayerManager.singleton.players.Any(p =>
        {
            if (p == null)
            {
                return false;
            }

            Handcuffs hc = p.GetComponent<Handcuffs>();
            return hc != null && hc.cuffTarget == __instance.gameObject;
        });
        bool changeTeam = ConfigFile.ServerConfig.GetBool("cuffed_escapee_change_team", false);

        if (team == Team.CDP)
        {
            newRole = changeTeam && isCuffed ? RoleTypeEnum.NtfCadet : RoleTypeEnum.ChaosInsurgency;
        }
        else if (team == Team.RSC)
        {
            newRole = changeTeam && isCuffed ? RoleTypeEnum.ChaosInsurgency : RoleTypeEnum.NtfScientist;
        }
#else
        if (team == Team.CDP)
        {
            newRole = RoleTypeEnum.ChaosInsurgency;
        }
        else if (team == Team.RSC)
        {
            newRole = RoleTypeEnum.NtfScientist;
        }
#endif

        if (newRole == RoleTypeEnum.None)
        {
            return false;
        }

        var ev = new PlayerEscapingEventArgs(player, oldRole, newRole);
        PlayerEvents.OnPlayerEscaping(ev);

        if (!ev.IsAllowed || ev.NewRole == null || ev.NewRole == RoleTypeEnum.None)
        {
            return false;
        }

        RoleChangeGuard.InEscape = true;
        try
        {
#if SERVER_IS_5
            RoundSummary summary = GameObject.Find("Host")?.GetComponent<RoundSummary>();
            if (summary != null)
            {
                if (team == Team.CDP)
                {
                    summary.summary.classD_escaped++;
                }
                else if (team == Team.RSC)
                {
                    summary.summary.scientists_escaped++;
                }
            }

            __instance.SetPlayersClass(ev.NewRole.Value, __instance.gameObject);
#elif SERVER_IS_6
            __instance.SetPlayersClass(ev.NewRole.Value, __instance.gameObject);
            if (team == Team.CDP)
            {
                RoundSummary.escaped_ds++;
            }
            else if (team == Team.RSC)
            {
                RoundSummary.escaped_scientists++;
            }
#elif SERVER_GE_7 && SERVER_LE_8
            __instance.SetPlayersClass(ev.NewRole.Value, __instance.gameObject, false);
            if (team == Team.CDP)
            {
                RoundSummary.escaped_ds++;
            }
            else if (team == Team.RSC)
            {
                RoundSummary.escaped_scientists++;
            }
#endif
        }
        finally
        {
            RoleChangeGuard.InEscape = false;
        }

        PlayerEvents.OnPlayerEscaped(new PlayerEscapedEventArgs(player, oldRole, player.RoleType));
        return false;
    }
#elif SERVER_GE_9 && SERVER_LE_10
    [HarmonyPrefix]
    public static bool Prefix(CharacterClassManager __instance)
    {
        if (!NetworkServer.active || __instance == null)
        {
            return true;
        }

        if (!__instance._interactRateLimit.CanExecute(true))
        {
            return false;
        }

        Escape escape = __instance.GetComponent<Escape>();
        if (escape == null || Vector3.Distance(__instance.transform.position, escape.worldPosition) >= (float)(Escape.radius * 2))
        {
            return false;
        }

        PlayerWrapper player = PlayerWrapper.Get(__instance.gameObject);
        if (player == null)
        {
            return false;
        }

        bool isCuffed = false;
#if SERVER_IS_9
        Handcuffs component = __instance.GetComponent<Handcuffs>();
        if (component != null && component.CufferId >= 0 && ConfigFile.ServerConfig.GetBool("cuffed_escapee_change_team", true))
        {
            GameObject cufferObj = component.GetCuffer(component.CufferId);
            CharacterClassManager cufferCcm = cufferObj != null ? cufferObj.GetComponent<CharacterClassManager>() : null;
            if (cufferCcm != null)
            {
                if (__instance.CurClass == global::RoleType.Scientist &&
                    (cufferCcm.CurClass == global::RoleType.ChaosInsurgency || cufferCcm.CurClass == global::RoleType.ClassD))
                {
                    isCuffed = true;
                }

                if (__instance.CurClass == global::RoleType.ClassD &&
                    (cufferCcm.Classes.SafeGet(cufferCcm.CurClass).team == Team.MTF || cufferCcm.CurClass == global::RoleType.Scientist))
                {
                    isCuffed = true;
                }
            }
        }

        Team team = __instance.Classes.SafeGet(__instance.CurClass).team;
#elif SERVER_IS_10
        Handcuffs handcuffs = __instance._hub.handcuffs;
        if (handcuffs.ForceCuff && CharacterClassManager.ForceCuffedChangeTeam)
        {
            isCuffed = true;
        }

        if (handcuffs.CufferId >= 0 && CharacterClassManager.CuffedChangeTeam)
        {
            CharacterClassManager cufferCcm = ReferenceHub.GetHub(handcuffs.GetCuffer(handcuffs.CufferId)).characterClassManager;
            if (__instance.CurClass == global::RoleType.Scientist &&
                (cufferCcm.CurClass == global::RoleType.ChaosInsurgency || cufferCcm.CurClass == global::RoleType.ClassD))
            {
                isCuffed = true;
            }

            if (__instance.CurClass == global::RoleType.ClassD &&
                (cufferCcm.CurRole.team == Team.MTF || cufferCcm.CurClass == global::RoleType.Scientist))
            {
                isCuffed = true;
            }
        }

        Team team = __instance.CurRole.team;
#endif

        RoleTypeEnum oldRole = player.RoleType;
        RoleTypeEnum newRole = RoleTypeEnum.None;

        if (team == Team.CDP)
        {
            newRole = isCuffed ? RoleTypeEnum.NtfCadet : RoleTypeEnum.ChaosInsurgency;
        }
        else if (team == Team.RSC)
        {
            newRole = isCuffed ? RoleTypeEnum.ChaosInsurgency : RoleTypeEnum.NtfScientist;
        }

        if (newRole == RoleTypeEnum.None)
        {
            return false;
        }

        var ev = new PlayerEscapingEventArgs(player, oldRole, newRole);
        PlayerEvents.OnPlayerEscaping(ev);

        if (!ev.IsAllowed || ev.NewRole == null || ev.NewRole == RoleTypeEnum.None)
        {
            return false;
        }

        RoleChangeGuard.InEscape = true;
        try
        {
            __instance.SetPlayersClass(ev.NewRole.Value, __instance.gameObject, false, true);
        }
        finally
        {
            RoleChangeGuard.InEscape = false;
        }

        if ((team == Team.CDP && isCuffed) || (team == Team.RSC && !isCuffed))
        {
            RoundSummary.escaped_scientists++;
#if SERVER_IS_10
            string ticketKey = team == Team.CDP ? "respawn_tickets_mtf_classd_cuffed_count" : "respawn_tickets_mtf_scientist_count";
            RespawnTickets.Singleton.GrantTickets(SpawnableTeamType.NineTailedFox, ConfigFile.ServerConfig.GetInt(ticketKey, 1), false);
#endif
        }
        else
        {
            RoundSummary.escaped_ds++;
#if SERVER_IS_10
            string ticketKey = team == Team.RSC ? "respawn_tickets_ci_scientist_cuffed_count" : "respawn_tickets_ci_classd_count";
            int defaultTickets = team == Team.RSC ? 2 : 1;
            RespawnTickets.Singleton.GrantTickets(SpawnableTeamType.ChaosInsurgency, ConfigFile.ServerConfig.GetInt(ticketKey, defaultTickets), false);
#endif
        }

#if SERVER_IS_10
        escape.TargetShowEscapeMessage(__instance.connectionToClient, team == Team.CDP, isCuffed);
#endif

        PlayerEvents.OnPlayerEscaped(new PlayerEscapedEventArgs(player, oldRole, player.RoleType));
        return false;
    }
#elif SERVER_IS_11
    [HarmonyPrefix]
    public static bool Prefix(CharacterClassManager __instance)
    {
        if (!NetworkServer.active || __instance == null)
        {
            return true;
        }

        if (!__instance._interactRateLimit.CanExecute(true))
        {
            return false;
        }

        Escape escape = __instance.GetComponent<Escape>();
        if (escape == null || Vector3.Distance(__instance.transform.position, escape.worldPosition) >= (float)(Escape.radius * 2))
        {
            return false;
        }

        PlayerWrapper player = PlayerWrapper.Get(__instance.gameObject);
        if (player == null)
        {
            return false;
        }

        bool isCuffed = false;
        foreach (InventorySystem.Disarming.DisarmedPlayers.DisarmedEntry entry in InventorySystem.Disarming.DisarmedPlayers.Entries)
        {
            if (entry.DisarmedPlayer == __instance._hub.networkIdentity.netId)
            {
                if (entry.Disarmer == 0U)
                {
                    isCuffed = CharacterClassManager.ForceCuffedChangeTeam;
                    break;
                }

                if (!ReferenceHub.TryGetHubNetID(entry.Disarmer, out ReferenceHub disarmerHub))
                {
                    break;
                }

                CharacterClassManager disarmerCcm = disarmerHub.characterClassManager;
                if (__instance.CurClass == global::RoleType.Scientist && disarmerCcm.Faction == Faction.FoundationEnemy)
                {
                    isCuffed = true;
                }

                if (__instance.CurClass == global::RoleType.ClassD && disarmerCcm.Faction == Faction.FoundationStaff)
                {
                    isCuffed = true;
                }
            }
        }

        Team team = __instance.CurRole.team;
        RoleTypeEnum oldRole = player.RoleType;
        RoleTypeEnum newRole = RoleTypeEnum.None;

        if (team == Team.CDP)
        {
            newRole = isCuffed ? RoleTypeEnum.NtfPrivate : RoleTypeEnum.ChaosConscript;
        }
        else if (team == Team.RSC)
        {
            newRole = isCuffed ? RoleTypeEnum.ChaosConscript : RoleTypeEnum.NtfSpecialist;
        }

        if (newRole == RoleTypeEnum.None)
        {
            return false;
        }

        var ev = new PlayerEscapingEventArgs(player, oldRole, newRole);
        PlayerEvents.OnPlayerEscaping(ev);

        if (!ev.IsAllowed || ev.NewRole == null || ev.NewRole == RoleTypeEnum.None)
        {
            return false;
        }

        RoleChangeGuard.InEscape = true;
        try
        {
            __instance.SetPlayersClass(ev.NewRole.Value, __instance.gameObject, CharacterClassManager.SpawnReason.Escaped, false);
        }
        finally
        {
            RoleChangeGuard.InEscape = false;
        }

        if ((team == Team.CDP && isCuffed) || (team == Team.RSC && !isCuffed))
        {
            string ticketKey = team == Team.CDP ? "respawn_tickets_mtf_classd_cuffed_count" : "respawn_tickets_mtf_scientist_count";
            RespawnTickets.Singleton.GrantTickets(SpawnableTeamType.NineTailedFox, ConfigFile.ServerConfig.GetInt(ticketKey, 1), false);
        }
        else
        {
            string ticketKey = team == Team.RSC ? "respawn_tickets_ci_scientist_cuffed_count" : "respawn_tickets_ci_classd_count";
            int defaultTickets = team == Team.RSC ? 2 : 1;
            RespawnTickets.Singleton.GrantTickets(SpawnableTeamType.ChaosInsurgency, ConfigFile.ServerConfig.GetInt(ticketKey, defaultTickets), false);
        }

        escape.TargetShowEscapeMessage(__instance.connectionToClient, team == Team.CDP, isCuffed);

        PlayerEvents.OnPlayerEscaped(new PlayerEscapedEventArgs(player, oldRole, player.RoleType));
        return false;
    }
#elif SERVER_GE_12
    public struct EscapeState
    {
        public bool Executed;
        public PlayerWrapper Player;
        public RoleTypeEnum OldRole;
    }

    [HarmonyPrefix]
    public static bool Prefix(ReferenceHub hub, out EscapeState __state)
    {
        __state = default;

        if (!NetworkServer.active || hub == null)
        {
            return true;
        }

#if SERVER_GE_14
        // v14 calls this every frame for every player and checks the escape zone itself.
        if (!Escape.CanEscape(hub, out var fpcRole, out _))
        {
            return false;
        }

        Escape.EscapeScenarioType scenario = fpcRole is PlayerRoles.HumanRole humanRole
            ? Escape.ServerGetScenario(hub, humanRole)
            : Escape.EscapeScenarioType.None;
        if (scenario == Escape.EscapeScenarioType.None)
        {
            // Let the game run, so LabApi plugins can still create custom escapes.
            return true;
        }
#else
        Escape.EscapeScenarioType scenario = Escape.ServerGetScenario(hub);
        if (scenario == Escape.EscapeScenarioType.None)
        {
            return false;
        }
#endif

        PlayerWrapper player = PlayerWrapper.Get(hub);
        if (player == null)
        {
            return false;
        }

        RoleTypeEnum oldRole = player.RoleType;
        RoleTypeEnum newRole = scenario switch
        {
            Escape.EscapeScenarioType.ClassD or Escape.EscapeScenarioType.CuffedScientist => RoleTypeEnum.ChaosConscript,
            Escape.EscapeScenarioType.CuffedClassD => RoleTypeEnum.NtfPrivate,
            Escape.EscapeScenarioType.Scientist => RoleTypeEnum.NtfSpecialist,
            _ => RoleTypeEnum.None,
        };

        var ev = new PlayerEscapingEventArgs(player, oldRole, newRole);
        PlayerEvents.OnPlayerEscaping(ev);

        if (!ev.IsAllowed || ev.NewRole == null || ev.NewRole == RoleTypeEnum.None)
        {
            return false;
        }

        RoleChangeGuard.InEscape = true;
        RoleChangeGuard.PendingEscapeRole = ev.NewRole;
        __state = new EscapeState
        {
            Executed = true,
            Player = player,
            OldRole = oldRole,
        };

        return true;
    }

    [HarmonyPostfix]
    public static void Postfix(EscapeState __state)
    {
        if (!__state.Executed)
        {
            return;
        }

        RoleChangeGuard.InEscape = false;
        RoleChangeGuard.PendingEscapeRole = null;

#if SERVER_GE_14
        // A LabApi handler may still have cancelled the escape after our event.
        if (__state.Player != null && __state.Player.RoleType != __state.OldRole)
#else
        if (__state.Player != null)
#endif
        {
            PlayerEvents.OnPlayerEscaped(new PlayerEscapedEventArgs(__state.Player, __state.OldRole, __state.Player.RoleType));
        }
    }
#endif
}
