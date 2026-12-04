namespace LegacyLab.API.Events;

/// <summary>
/// Base class for event handlers. Override the <c>On*</c> methods you need.
/// </summary>
/// <remarks>
/// Non-abstract subclasses in a plugin assembly are instantiated and registered automatically while
/// <see cref="Loader.Plugin.Plugin.AutoRegisterModules"/> is <see langword="true"/>. Other instances can be
/// registered manually with <see cref="EventManager.RegisterHandler"/>.
/// </remarks>
public abstract partial class EventModule
{
    /// <summary>
    /// Gets a value indicating whether <see cref="EventManager"/> may warn that this module handles an event the running
    /// game version never raises. Override it with <see langword="false"/> in modules meant to run on many versions.
    /// </summary>
    /// <remarks>
    /// <see cref="Features.VersionSupport.EventWarningsEnabled"/> turns the warning off for every module of every
    /// plugin.
    /// </remarks>
    protected internal virtual bool WarnUnsupportedEvents => true;

    /// <summary>
    /// Called right after the module's event handlers have been bound by <see cref="EventManager"/>.
    /// </summary>
    /// <remarks>
    /// Use it for one-time initialization. All <c>On*</c> event handlers of this module are already active at this point.
    /// </remarks>
    public virtual void OnLoad()
    {
    }

    /// <summary>
    /// Called right before the module's event handlers are unbound by <see cref="EventManager"/>.
    /// </summary>
    /// <remarks>
    /// Use it to release resources and clean up state created in <see cref="OnLoad"/>. Event handlers are still active during this call.
    /// </remarks>
    public virtual void OnUnload()
    {
    }
}
