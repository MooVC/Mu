namespace Mu.Serialization;

using ProtoBuf.Meta;

/// <summary>
/// Registers serialization contracts with a protobuf-net runtime model.
/// </summary>
public interface IBinder
{
    /// <summary>
    /// Applies the contracts defined by this binder to the supplied model.
    /// </summary>
    /// <param name="model">The runtime model to configure.</param>
    /// <returns>The configured runtime model.</returns>
    static abstract RuntimeTypeModel Bind(RuntimeTypeModel model);
}