using System.ComponentModel;

namespace MistakenLab.Template;

/// <summary>
/// Plugin configuration.
/// </summary>
public class Config
{
    /// <summary>
    /// Gets or sets a value indicating whether the plugin is enabled.
    /// </summary>
    [Description("Whether the plugin is enabled.")]
    public bool IsEnabled { get; set; } = true;
}
