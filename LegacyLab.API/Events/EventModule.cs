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
}
