namespace Mu.Composition;

/// <summary>
/// Collects the listener ports required by the hosted features.
/// </summary>
internal sealed class IpcHostConfiguration
{
    /// <summary>
    /// Gets the ports that accept gRPC calls.
    /// </summary>
    /// <value>The distinct ports that require HTTP/2.</value>
    public HashSet<int> GrpcPorts { get; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether to create a listener when no ports were registered.
    /// </summary>
    /// <value><see langword="true"/> to listen on the default gRPC port when the port sets are empty.</value>
    public bool UseDefaultPort { get; set; }

    /// <summary>
    /// Gets the ports that accept Web API requests.
    /// </summary>
    /// <value>The distinct ports that require HTTP/1.1.</value>
    public HashSet<int> WebApiPorts { get; } = [];
}