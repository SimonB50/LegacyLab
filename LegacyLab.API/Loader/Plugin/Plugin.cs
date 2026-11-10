using System;

using LegacyLab.API.Enums.Plugin;

namespace LegacyLab.API.Loader.Plugin;

/// <summary>
/// Base class for every LegacyLab plugin. Use <see cref="Plugin{TConfig}"/> when the plugin needs a config file.
/// </summary>
public abstract class Plugin
{
    /// <summary>
    /// Gets the plugin author.
    /// </summary>
    public abstract string Author { get; }

    /// <summary>
    /// Gets the plugin name. Also used for the default config file name.
    /// </summary>
    public abstract string Name { get; }

    /// <summary>
    /// Gets a short plugin description.
    /// </summary>
    public virtual string Description { get; }

    /// <summary>
    /// Gets the plugin version.
    /// </summary>
    public abstract Version Version { get; }

    /// <summary>
    /// Gets or sets the load priority. Plugins with a lower value are enabled first.
    /// </summary>
    public virtual LoadPriority Priority { get; set; } = LoadPriority.Medium;

    /// <summary>
    /// Gets a value indicating whether the plugin should be enabled.
    /// Checked by the loader after config is loaded. Defaults to <see langword="true"/>.
    /// </summary>
    public virtual bool IsEnabled { get; } = true;

    /// <summary>
    /// Gets a value indicating whether <see cref="Events.EventModule"/> classes in this plugin's assembly
    /// should be automatically instantiated and registered. Defaults to <see langword="true"/>.
    /// </summary>
    public virtual bool AutoRegisterModules { get; } = true;

    /// <summary>
    /// Gets a value indicating whether <see cref="Features.Commands.CommandAttribute"/> methods in this plugin's
    /// assembly should be registered automatically when the plugin is enabled. Defaults to <see langword="true"/>.
    /// </summary>
    public virtual bool AutoRegisterCommands { get; } = true;

    /// <summary>
    /// Called when the plugin is enabled, after its config has been loaded.
    /// </summary>
    public abstract void OnEnabled();

    /// <summary>
    /// Called when the plugin is disabled.
    /// </summary>
    public abstract void OnDisabled();

    /// <summary>
    /// Loads the plugin configuration. Plugins without a config have nothing to load.
    /// </summary>
    internal virtual void LoadConfig()
    {
    }
}
