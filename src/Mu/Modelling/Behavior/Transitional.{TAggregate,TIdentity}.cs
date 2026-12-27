namespace Mu.Modelling.Behavior;

using Mu.Modelling;
using Mu.Modelling.State;
using ProtoBuf;

/// <summary>
/// Represents a transitional use case targeting a specific aggregate reference.
/// </summary>
/// <typeparam name="TAggregate">The aggregate type being transitioned.</typeparam>
/// <typeparam name="TIdentity">The identity type for the aggregate.</typeparam>
public abstract record Transitional<TAggregate, TIdentity>
    : Transitional
    where TAggregate : Aggregate
    where TIdentity : struct
{
    private static readonly Representation _model = typeof(TAggregate);

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Transitional{TAggregate, TIdentity}"/> record.
    /// </summary>
    /// <param name="target">The aggregate identity and revision to change.</param>
    protected Transitional(Reference<TIdentity> target)
    {
        Target = target;
    }

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Transitional{TAggregate, TIdentity}"/> record with the original causal metadata.
    /// </summary>
    /// <param name="identity">The original causal identifier.</param>
    /// <param name="proposed">The original proposal timestamp.</param>
    /// <param name="target">The aggregate identity and revision to change.</param>
    protected Transitional(Guid identity, DateTimeOffset proposed, Reference<TIdentity> target)
        : base(identity, proposed)
    {
        Target = target;
    }

    /// <summary>
    /// Gets the aggregate reference targeted by the transition.
    /// </summary>
    /// <value>The aggregate identity and revision to change.</value>
    public Reference<TIdentity> Target { get; init; }

    /// <inheritdoc/>
    public override Representation Model => _model;
}