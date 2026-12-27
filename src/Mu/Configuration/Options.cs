namespace Mu.Configuration;

/// <summary>
/// Configures how the application hosts or calls a feature.
/// </summary>
public record Options
{
    /// <summary>
    /// Gets the execution mode.
    /// </summary>
    /// <value>The selected mode. Features run locally by default.</value>
    public ModeType Mode { get; init; } = ModeType.Hosted;

    /// <summary>
    /// Gets the settings for local execution.
    /// </summary>
    /// <value>The server settings used in hosted mode.</value>
    public Hosted Hosted { get; init; } = new();

    /// <summary>
    /// Gets the settings for remote execution.
    /// </summary>
    /// <value>The client settings used in remote mode.</value>
    public Remote Remote { get; init; } = new();
}