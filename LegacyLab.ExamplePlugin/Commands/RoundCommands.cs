using System;
using System.Collections.Generic;
using System.Text;

using LegacyLab.API.Enums;
using LegacyLab.API.Enums.Plugin;
using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.Patches.RemoteAdmin;
using LegacyLab.API.Features;
using LegacyLab.API.Features.Wrappers;
using LegacyLab.API.Loader.Plugin;

using Decontamination = LegacyLab.API.Features.Wrappers.Decontamination;
using Door = LegacyLab.API.Features.Wrappers.Door;
using Elevator = LegacyLab.API.Features.Wrappers.Elevator;
using Intercom = LegacyLab.API.Features.Wrappers.Intercom;
using Map = LegacyLab.API.Features.Wrappers.Map;
using Respawn = LegacyLab.API.Features.Wrappers.Respawn;
using Room = LegacyLab.API.Features.Wrappers.Room;
using Round = LegacyLab.API.Features.Wrappers.Round;
using TeslaGate = LegacyLab.API.Features.Wrappers.TeslaGate;
using Warhead = LegacyLab.API.Features.Wrappers.Warhead;

namespace LegacyLab.ExamplePlugin;

public partial class ExamplePlugin
{
    private void OnTestRoundCommand(RaContext ctx)
    {
        string action = string.IsNullOrEmpty(ctx.XValue) ? "status" : ctx.XValue.Trim().ToLowerInvariant();
        switch (action)
        {
            case "start":
                Round.Start();
                ctx.Reply("Round forced to start via Round.Start()!", true);
                break;

            case "end":
                Round.End();
                ctx.Reply("Round forced to end via Round.End()!", true);
                break;

            case "restart":
                Round.Restart();
                ctx.Reply("Round restart initiated via Round.Restart()!", true);
                break;

            case "lock":
                Round.RoundLock = true;
                ctx.Reply("RoundLock enabled via Round.RoundLock = true!", true);
                break;

            case "unlock":
                Round.RoundLock = false;
                ctx.Reply("RoundLock disabled via Round.RoundLock = false!", true);
                break;

            case "llock":
                Round.LobbyLock = true;
                ctx.Reply("LobbyLock enabled via Round.LobbyLock = true!", true);
                break;

            case "lunlock":
                Round.LobbyLock = false;
                ctx.Reply("LobbyLock disabled via Round.LobbyLock = false!", true);
                break;

            default:
                ctx.Reply($"Round Status: IsStarted={Round.IsStarted}, IsEnded={Round.IsEnded}, IsLobby={Round.IsLobby}, Duration={Round.Duration.Minutes:D2}:{Round.Duration.Seconds:D2}, RoundNumber={Round.RoundNumber}, LobbyTime={Round.LobbyTimeRemaining}s, RoundLock={Round.RoundLock}, LobbyLock={Round.LobbyLock}, Kills={Round.Kills}, EscapedD={Round.EscapedClassD}, EscapedSci={Round.EscapedScientists}, SurvivingSCPs={Round.SurvivingSCPs}, Zombies={Round.Zombies}", true);
                break;
        }
    }

    private void OnTestRespawnCommand(RaContext ctx)
    {
        string action = !string.IsNullOrEmpty(ctx.XValue) ? ctx.XValue.Trim().ToLowerInvariant() : "status";
        switch (action)
        {
            case "mtf":
            case "ntf":
                Respawn.SpawnMtf();
                ctx.Reply("Forced MTF respawn wave via Respawn.SpawnMtf()!", true);
                break;

            case "chaos":
            case "ci":
                Respawn.SpawnChaos();
                ctx.Reply("Forced Chaos Insurgency respawn wave via Respawn.SpawnChaos()!", true);
                break;

            case "time":
                if (float.TryParse(ctx.Reason, out float seconds))
                {
                    Respawn.TimeUntilRespawn = seconds;
                    ctx.Reply($"Set Respawn.TimeUntilRespawn to {seconds:0.#}s!", true);
                }
                else
                {
                    ctx.Reply("Usage: TESTRESPAWN time <seconds>", false);
                }

                break;

            default:
                ctx.Reply($"Respawn Status: NextKnownTeam={Respawn.NextKnownTeam}, TimeUntilRespawn={Respawn.TimeUntilRespawn:0.#}s, IsSpawning={Respawn.IsSpawning}", true);
                break;
        }
    }

    private void OnTestCassieCommand(RaContext ctx)
    {
        string action = ctx.Arguments != null && ctx.Arguments.Length > 1
            ? ctx.Arguments[1].Trim().ToLowerInvariant()
            : "status";
        string words = ctx.Arguments != null && ctx.Arguments.Length > 2
            ? string.Join(" ", ctx.Arguments, 2, ctx.Arguments.Length - 2).Trim()
            : "M T F UNIT EPSILON 11 DESIGNATED ALPHA 1 HAS ENTERED THE FACILITY";

        switch (action)
        {
            case "say":
            case "msg":
                Cassie.Message(words, makeHold: false, makeNoise: true, isSubtitles: true);
                ctx.Reply($"Sent CASSIE message (est. {Cassie.CalculateDuration(words):0.#}s): \"{words}\"", true);
                break;

            case "glitch":
                Cassie.GlitchyMessage(words, 0.25f, 0.15f);
                ctx.Reply($"Sent glitchy CASSIE message: \"{words}\"", true);
                break;

            case "clear":
                Cassie.Clear();
                ctx.Reply("Cleared CASSIE queue!", true);
                break;

            default:
                ctx.Reply($"CASSIE Status: IsSpeaking={Cassie.IsSpeaking}", true);
                break;
        }
    }
}
