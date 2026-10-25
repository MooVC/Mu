namespace Mu.Configuration;

using System.ComponentModel;
using Monify;

[Monify<string>]
[TypeConverter(typeof(StringValueTypeConverter<ModeType>))]
public sealed partial record ModeType
{
    public static readonly ModeType Hosted = new(nameof(Hosted));

    public static readonly ModeType Remote = new(nameof(Remote));

    public override string ToString()
    {
        return _value;
    }
}