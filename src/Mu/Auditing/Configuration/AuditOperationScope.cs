namespace Mu.Auditing.Configuration;

using System.ComponentModel;
using Monify;
using Mu.Configuration;

/// <summary>
/// Determines which operations an auditor captures.
/// </summary>
[Monify<string>]
[TypeConverter(typeof(StringValueTypeConverter<AuditOperationScope>))]
public sealed partial record AuditOperationScope
{
    /// <summary>
    /// Includes operations initiated both inside and outside the application.
    /// </summary>
    public static readonly AuditOperationScope All = new(nameof(All));

    /// <summary>
    /// Includes only operations initiated outside the application.
    /// </summary>
    public static readonly AuditOperationScope External = new(nameof(External));

    /// <summary>
    /// Returns the configured audit scope name.
    /// </summary>
    /// <returns>The name used for this scope in configuration.</returns>
    public override string ToString()
    {
        return _value;
    }
}