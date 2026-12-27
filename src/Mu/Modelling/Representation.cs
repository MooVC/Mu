namespace Mu.Modelling;

using System;
using Ardalis.GuardClauses;
using MooVC;
using Mu.Modelling.State;
using ProtoBuf;
using static Mu.Modelling.Representation_Resources;

/// <summary>
/// Describes the aggregate model metadata used by causal messages.
/// </summary>
[ProtoContract(SkipConstructor = true)]
public sealed record Representation
{
    private static readonly Type _basis = typeof(Aggregate);

    private Representation(Type type)
    {
        if (!_basis.IsAssignableFrom(type))
        {
            throw new ArgumentException(TypeAggregateRequired.Format(type, _basis), nameof(type));
        }

        if (IsUnsealedOrAbstractAggregate(type))
        {
            throw new ArgumentException(TypeSealedConcreteRequired.Format(type, _basis), nameof(type));
        }

        if (type.Assembly is null || type.FullName is null || type.Namespace is null)
        {
            throw new ArgumentException(TypeFullNameRequired.Format(type), nameof(type));
        }

        Name = type.FullName[(type.Namespace.Length + 1)..];
        Namespace = type.Namespace;
        Assembly = type.Assembly.GetName().Name ?? string.Empty;
    }

    /// <summary>
    /// Gets the assembly name containing the aggregate type.
    /// </summary>
    /// <value>The simple name of the assembly that defines the aggregate.</value>
    [ProtoMember(1, Name = nameof(Assembly))]
    public string Assembly { get; }

    /// <summary>
    /// Gets the aggregate type name.
    /// </summary>
    /// <value>The runtime type name without the namespace.</value>
    [ProtoMember(2, Name = nameof(Name))]
    public string Name { get; }

    /// <summary>
    /// Gets the namespace containing the aggregate type.
    /// </summary>
    /// <value>The namespace used to resolve the aggregate type.</value>
    [ProtoMember(3, Name = nameof(Namespace))]
    public string Namespace { get; }

    /// <summary>
    /// Describes an aggregate type using its assembly, namespace and type name.
    /// </summary>
    /// <param name="type">The aggregate type to describe.</param>
    /// <returns>The model metadata for the aggregate.</returns>
    public static implicit operator Representation(Type type)
    {
        _ = Guard.Against.Null(type, message: ImplicitTypeRequired);

        return new Representation(type);
    }

    /// <summary>
    /// Resolves the runtime aggregate type from its model metadata.
    /// </summary>
    /// <param name="model">The aggregate model to resolve.</param>
    /// <returns>The matching runtime type.</returns>
    public static implicit operator Type(Representation model)
    {
        _ = Guard.Against.Null(model, message: ImplicitModelRequired);

        Type type = Type.GetType($"{model.Namespace}.{model.Name}, {model.Assembly}", throwOnError: false)
            ?? throw new ArgumentException(ImplicitModelTypeRequired.Format(model));

        return type;
    }

    private static bool IsUnsealedOrAbstractAggregate(Type type)
    {
        return type != _basis && (type.IsAbstract || !type.IsSealed);
    }
}