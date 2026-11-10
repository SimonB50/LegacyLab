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

/// <summary>
/// The example event handlers, split by category into the files of the Events folder
/// (Server, Player, Round, Facility). Registered automatically because it derives from <see cref="EventModule"/>.
/// </summary>
public partial class ExampleEvents : EventModule
{
    private static readonly Dictionary<int, int> SpinbotStreakByPlayerId = new();
}
