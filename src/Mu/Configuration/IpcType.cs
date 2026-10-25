namespace Mu.Configuration;

using System.ComponentModel;
using Monify;

[Monify<string>]
[TypeConverter(typeof(StringValueTypeConverter<IpcType>))]
public sealed partial record IpcType
{
    public static readonly IpcType Grpc = new(nameof(Grpc));

    public static readonly IpcType None = new(nameof(None));

    public static readonly IpcType WebApi = new(nameof(WebApi));

    public override string ToString()
    {
        return _value;
    }
}