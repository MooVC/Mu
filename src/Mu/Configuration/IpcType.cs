namespace Mu.Configuration;

using System.ComponentModel;
using Monify;

/// <summary>
/// Identifies the transport used to expose or invoke a feature.
/// </summary>
[Monify<string>]
[TypeConverter(typeof(StringValueTypeConverter<IpcType>))]
public sealed partial record IpcType
{
    /// <summary>
    /// Selects the gRPC transport.
    /// </summary>
    public static readonly IpcType Grpc = new(nameof(Grpc));

    /// <summary>
    /// Disables interprocess communication for the feature.
    /// </summary>
    public static readonly IpcType None = new(nameof(None));

    /// <summary>
    /// Selects the HTTP Web API transport.
    /// </summary>
    public static readonly IpcType WebApi = new(nameof(WebApi));

    /// <summary>
    /// Returns the transport name.
    /// </summary>
    /// <returns>The transport name used in configuration.</returns>
    public override string ToString()
    {
        return _value;
    }
}