namespace Mu.Configuration;

/// <summary>
/// Configures the transport and listeners for a locally hosted feature.
/// </summary>
public sealed partial record Hosted
{
    /// <summary>
    /// Gets the transport used for this feature.
    /// </summary>
    /// <value>The selected transport. The default is gRPC.</value>
    public IpcType Ipc { get; init; } = IpcType.Grpc;

    /// <summary>
    /// Gets the gRPC settings.
    /// </summary>
    /// <value>The options applied when gRPC is selected.</value>
    public GrpcOptions Grpc { get; init; } = new();

    /// <summary>
    /// Gets the Web API settings.
    /// </summary>
    /// <value>The options applied when the Web API transport is selected.</value>
    public WebApiOptions WebApi { get; init; } = new();
}