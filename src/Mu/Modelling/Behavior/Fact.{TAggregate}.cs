namespace Mu.Modelling.Behavior;

using System;
using Mu.Modelling;
using Mu.Modelling.State;
using ProtoBuf;

/// <summary>
/// Represents a domain fact bound to a specific aggregate model.
/// </summary>
/// <typeparam name="TAggregate">The aggregate type associated with the fact.</typeparam>
public abstract record Fact<TAggregate>
    : Fact
    where TAggregate : Aggregate
{
    private static readonly Representation _model = typeof(TAggregate);

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Fact{TAggregate}"/> record with a new causal identifier.
    /// </summary>
    protected Fact()
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Fact{TAggregate}"/> record with the original causal metadata.
    /// </summary>
    /// <param name="identity">The original causal identifier.</param>
    /// <param name="proposed">The original proposal timestamp.</param>
    protected Fact(Guid identity, DateTimeOffset proposed)
        : base(identity, proposed)
    {
    }

    /// <inheritdoc/>
    public override Representation Model => _model;
}