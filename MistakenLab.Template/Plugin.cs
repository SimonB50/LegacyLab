using System;

using MistakenLab.API.Enums.Plugin;
using MistakenLab.API.Features;
using MistakenLab.API.Loader.Plugin;

namespace MistakenLab.Template;

/// <summary>
/// Main plugin class for MistakenLab.Template.
/// </summary>
public class Plugin : Plugin<Config>
{
    /// <inheritdoc />
    public override string Author => "PLUGIN_AUTHOR";

    /// <inheritdoc />
    public override string Name => "MistakenLab.Template";

    /// <inheritdoc />
    public override string Description => "PLUGIN_DESCRIPTION";

    /// <inheritdoc />
    public override Version Version => new(1, 0, 0);

    /// <inheritdoc />
    public override LoadPriority Priority { get; set; } = LoadPriority.Medium;

    /// <inheritdoc />
    public override bool IsEnabled => Config.IsEnabled;

    /// <inheritdoc />
    public override void OnEnabled()
    {
        ConsoleLogger.Info($"{Name} v{Version} enabled!");
    }

    /// <inheritdoc />
    public override void OnDisabled()
    {
        ConsoleLogger.Info($"{Name} disabled!");
    }
}
