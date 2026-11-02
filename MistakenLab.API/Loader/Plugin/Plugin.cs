using System;

using MistakenLab.API.Enums.Plugin;

namespace MistakenLab.API.Loader.Plugin;

public abstract class Plugin
{
    public abstract string Author { get; }

    public abstract string Name { get; }

    public virtual string Description { get; }

    public abstract Version Version { get; }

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

    public abstract void OnEnabled();

    public abstract void OnDisabled();
}
