using System;
using System.Collections.Generic;

using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Decontamination;
using LegacyLab.API.Events.EventArgs.Intercom;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.EventArgs.Round;
using LegacyLab.API.Events.EventArgs.Scp914;
using LegacyLab.API.Events.EventArgs.Server;
using LegacyLab.API.Events.EventArgs.Warhead;
using LegacyLab.API.Features;

namespace LegacyLab.ExamplePlugin;

public partial class ExampleEvents
{
    public override void OnRoundStarting(RoundStartingEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) Round is starting...");
    }

    public override void OnRoundStarted(RoundStartedEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) Round has started!");
    }

    public override void OnRoundEnding(RoundEndingEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Round is ending! Winning team: {ev.LeadingTeam}.");
    }

    public override void OnRoundEnded(RoundEndedEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Round has ended! Winning team: {ev.LeadingTeam}, Duration: {ev.Duration.Minutes:D2}:{ev.Duration.Seconds:D2}.");
    }

    public override void OnRestartingRound(RestartingRoundEventArgs ev)
    {
        ConsoleLogger.Info("[ExamplePlugin] (EventModule) Round is restarting...");
    }

    public override void OnRespawningTeam(RespawningTeamEventArgs ev)
    {
        ConsoleLogger.Info($"[ExamplePlugin] (EventModule) Team is respawning: {ev.Team}.");

        if (ExamplePlugin.BlockRespawn)
        {
            ev.IsAllowed = false;
            ConsoleLogger.Warn($"[ExamplePlugin] Blocked team respawn ({ev.Team}) (EVENTBLOCK active).");
        }
    }
}
