namespace Mu.Persistence.Configuration;

using System.ComponentModel;
using Monify;
using Mu.Configuration;

/// <summary>
/// Identifies a write store provider by its configuration name.
/// </summary>
[Monify<string>]
[TypeConverter(typeof(StringValueTypeConverter<WriteStoreType>))]
public sealed partial record WriteStoreType
{
    /// <summary>
    /// Returns the provider name used in configuration.
    /// </summary>
    /// <returns>The name supplied when this selection was created.</returns>
    public override string ToString()
    {
        return _value;
    }
}