namespace Mu.Persistence.Configuration;

using System.ComponentModel;
using Monify;
using Mu.Configuration;

[Monify<string>]
[TypeConverter(typeof(StringValueTypeConverter<WriteStoreType>))]
public sealed partial record WriteStoreType
{
    public static readonly WriteStoreType InMemory = new(nameof(InMemory));

    public override string ToString()
    {
        return _value;
    }
}