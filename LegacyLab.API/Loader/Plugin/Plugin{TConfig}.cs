namespace LegacyLab.API.Loader.Plugin;

/// <summary>
/// Base class for plugins with a YAML configuration file stored in the global configs directory.
/// </summary>
/// <typeparam name="TConfig">The configuration type. Its public properties are (de)serialized in snake_case.</typeparam>
public abstract class Plugin<TConfig> : Plugin
    where TConfig : class, new()
{
    /// <summary>
    /// Gets or sets the loaded configuration. Populated by the loader before <see cref="Plugin.OnEnabled"/>.
    /// </summary>
    public TConfig Config { get; set; } = new();

    /// <summary>
    /// Gets the configuration file name. Defaults to <c>{Name}.yml</c>.
    /// </summary>
    public virtual string ConfigName => $"{Name}.yml";

    /// <inheritdoc />
    internal override void LoadConfig() => ConfigLoader.LoadConfig(this);
}
