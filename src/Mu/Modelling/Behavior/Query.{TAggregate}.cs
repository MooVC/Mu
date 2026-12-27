namespace Mu.Modelling.Behavior;

using Mu.Modelling;
using Mu.Modelling.State;
using ProtoBuf;

/// <summary>
/// Represents a query use case bound to a specific aggregate model.
/// </summary>
/// <typeparam name="TAggregate">The aggregate type observed by the query.</typeparam>
public abstract record Query<TAggregate>
    : Query
    where TAggregate : Aggregate
{
    private static readonly Representation _model = typeof(TAggregate);

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Query{TAggregate}"/> record with a new causal identifier.
    /// </summary>
    protected Query()
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Query{TAggregate}"/> record with the original causal metadata.
    /// </summary>
    /// <param name="identity">The original causal identifier.</param>
    /// <param name="proposed">The original proposal timestamp.</param>
    protected Query(Guid identity, DateTimeOffset proposed)
        : base(identity, proposed)
    {
    }

    /// <inheritdoc/>
    public override Representation Model => _model;
}