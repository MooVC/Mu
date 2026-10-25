namespace Mu.Auditing.Configuration;

using System.ComponentModel;
using Monify;
using Mu.Configuration;

[Monify<string>]
[TypeConverter(typeof(StringValueTypeConverter<AuditorType>))]
public sealed partial record AuditorType
{
    public static readonly AuditorType InMemory = new(nameof(InMemory));

    public override string ToString()
    {
        return _value;
    }
}