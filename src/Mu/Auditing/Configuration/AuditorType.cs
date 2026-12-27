namespace Mu.Auditing.Configuration;

using System.ComponentModel;
using Monify;
using Mu.Configuration;

/// <summary>
/// Identifies an audit provider by its configuration name.
/// </summary>
[Monify<string>]
[TypeConverter(typeof(StringValueTypeConverter<AuditorType>))]
public sealed partial record AuditorType
{
    /// <summary>
    /// Selects the auditor that retains entries in process memory.
    /// </summary>
    public static readonly AuditorType InMemory = new(nameof(InMemory));

    /// <summary>
    /// Returns the name of the audit provider.
    /// </summary>
    /// <returns>The provider name used in configuration.</returns>
    public override string ToString()
    {
        return _value;
    }
}