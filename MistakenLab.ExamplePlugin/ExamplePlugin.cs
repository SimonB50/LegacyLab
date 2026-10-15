using System;

using MistakenLab.API.Enums.Plugin;
using MistakenLab.API.Features;
using MistakenLab.API.Loader.Plugin;

namespace MistakenLab.ExamplePlugin;

/// <summary>
/// A minimal example plugin demonstrating how to use plugin loader.
/// </summary>
public class ExamplePlugin : Plugin<ExampleConfig>
{
    public override string Author => "SkibidiSigma67";

    public override string Name => "ExamplePlugin";

    public override string Description => "A simple example plugin for reference.";

    public override Version Version => new(1, 0, 0);

    public override LoadPriority Priority { get; set; } = LoadPriority.Medium;

    /// <inheritdoc />
    public override bool IsEnabled => Config.IsEnabled;

    /// <inheritdoc />
    public override void OnEnabled()
    {
        ConsoleLogger.Info($"[{Name}] {Config.GreetingMessage}");
    }

    public override void OnDisabled()
    {
        ConsoleLogger.Info($"[{Name}] Goodbye!");
    }
}
