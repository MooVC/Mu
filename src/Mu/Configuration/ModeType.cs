namespace Mu.Configuration;

using System.ComponentModel;
using Monify;

/// <summary>
/// Selects where a feature executes.
/// </summary>
[Monify<string>]
[TypeConverter(typeof(StringValueTypeConverter<ModeType>))]
public sealed partial record ModeType
{
    /// <summary>
    /// Executes the feature in the current host.
    /// </summary>
    public static readonly ModeType Hosted = new(nameof(Hosted));

    /// <summary>
    /// Invokes the feature through a remote client.
    /// </summary>
    public static readonly ModeType Remote = new(nameof(Remote));

    /// <summary>
    /// Returns the execution mode name.
    /// </summary>
    /// <returns>The mode name used in configuration.</returns>
    public override string ToString()
    {
        return _value;
    }
}