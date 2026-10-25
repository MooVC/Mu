namespace Mu.Composition;

internal sealed class IpcHostConfiguration
{
    public HashSet<int> GrpcPorts { get; } = [];

    public bool UseDefaultPort { get; set; }

    public HashSet<int> WebApiPorts { get; } = [];
}