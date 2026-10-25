namespace Mu.Auditing.Configuration;

using System.ComponentModel;
using Monify;
using Mu.Configuration;

[Monify<string>]
[TypeConverter(typeof(StringValueTypeConverter<AuditOperationScope>))]
public sealed partial record AuditOperationScope
{
    public static readonly AuditOperationScope All = new(nameof(All));

    public static readonly AuditOperationScope External = new(nameof(External));

    public override string ToString()
    {
        return _value;
    }
}