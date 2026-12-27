namespace Mu.Modelling.Components.Syntax.CSharp;

using System.Text.Json;
using Light.GuardClauses;
using MooVC;
using MooVC.Syntax.CSharp;
using static Mu.Modelling.Components.Syntax.CSharp.RecordExtensions_Resources;
using Parameter = MooVC.Syntax.CSharp.Parameter;

/// <summary>
/// Preserves the positional constructor and deconstruction while validating required inputs.
/// </summary>
internal static partial class RecordExtensions
{
    /// <summary>
    /// Initializes required positional properties from their matching constructor parameters.
    /// </summary>
    /// <param name="record">The record with its primary constructor parameters.</param>
    /// <returns>The record with guarded property initializers.</returns>
    public static Record WithParameterGuards(this Record record)
    {
        _ = record.MustNotBeNull(message: WithParameterGuardsRecordRequired);

        foreach (Parameter parameter in record.Parameters)
        {
            if (parameter.Type.IsNullable || !parameter.Default.IsEmpty)
            {
                continue;
            }

            // A symbol can represent a user-defined struct. Only guard null references.
            string name = parameter.Name.ToSnippet(Variable.Options.Pascal).ToString();
            string message = JsonSerializer.Serialize(WithParameterGuardsParameterRequired.Format(name));

            record = record.WithProperties(property => property
                .Named(name)
                .OfType(parameter.Type)
                .WithBehaviours(behaviours => behaviours.WithSet(setter => setter.WithMode(Property.Methods.Setter.Modes.Init)))
                .WithDefault($"global::Light.GuardClauses.Check.MustNotBeNullReference({name}, message: {message});"));
        }

        return record;
    }
}