namespace MistakenLab.ExamplePlugin;

/// <summary>
/// Configuration for the <see cref="ExamplePlugin"/>.
/// </summary>
public class ExampleConfig
{
    /// <summary>
    /// Gets or sets a value indicating whether the plugin is enabled.
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets the greeting message displayed when the plugin is enabled.
    /// </summary>
    public string GreetingMessage { get; set; } = "Hello from ExamplePlugin!";
}
