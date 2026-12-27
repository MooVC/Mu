namespace Mu.Communications.Mediation.Configuration;

using System.ComponentModel;
using Monify;
using Mu.Configuration;

/// <summary>
/// Identifies the mediator implementation to register.
/// </summary>
[Monify<string>]
[TypeConverter(typeof(StringValueTypeConverter<MediatorType>))]
public sealed partial record MediatorType
{
    /// <summary>
    /// Resolves and executes handlers in memory.
    /// </summary>
    public static readonly MediatorType InMemory = new(nameof(InMemory));

    /// <inheritdoc/>
    public override string ToString()
    {
        return _value;
    }
}