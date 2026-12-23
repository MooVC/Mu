namespace Mu.Persistence;

using System.Collections.Immutable;
using Ardalis.GuardClauses;
using Mu.Communications.Messaging;
using Mu.Modelling.Behavior;
using Mu.Modelling.Services;
using Mu.Modelling.State;
using static Mu.Persistence.WriteStore_Resources;

/// <summary>
/// Persists aggregate changes by writing proposed facts to an event stream.
/// </summary>
public sealed class WriteStore<TAggregate, TIdentity>(IStream<TIdentity> stream, ITransform<TAggregate> transform)
    : IWriteStore<TAggregate, TIdentity>
    where TAggregate : Aggregate, new()
    where TIdentity : struct
{
    /// <summary>
    /// Rehydrates an aggregate from persisted events up to the requested revision.
    /// </summary>
    public async Task<TAggregate?> Get(TIdentity identity, ulong revision, CancellationToken cancellationToken)
    {
        // A default identity is a wildcard for stream queries, never a single aggregate.
        if (EqualityComparer<TIdentity>.Default.Equals(identity, default))
        {
            return default;
        }

        ImmutableArray<Event> events = await stream
            .Find(
                new()
                {
                    Identity = identity,
                    Revision = (From: 1ul, To: revision),
                },
                cancellationToken)
            .ConfigureAwait(false);

        if (events.Length == 0)
        {
            return default;
        }

        IEnumerable<Fact> facts = events.Select(@event => @event.Fact);
        TAggregate aggregate = transform.ApplyAll(new TAggregate(), facts);

        return aggregate with
        {
            Propositions = [],
            Revision = events[^1].Revision,
        };
    }

    /// <inheritdoc />
    public async Task<Revision> Save(TAggregate aggregate, TIdentity identity, CancellationToken cancellationToken)
    {
        _ = Guard.Against.Null(aggregate, message: SaveAggregateRequired);

        if (!aggregate.HasChanges)
        {
            return aggregate.Revision;
        }

        ulong number = checked(aggregate.Revision.Number + (ulong)aggregate.Propositions.Length);

        Task<DateTimeOffset> write = aggregate.Revision.Number == 0
            ? stream.Initiate(aggregate.Propositions, identity, cancellationToken)
            : stream.Append(aggregate.Propositions, identity, aggregate.Revision, cancellationToken);

        DateTimeOffset committedAt = await write.ConfigureAwait(false);

        return new Revision(committedAt, number);
    }
}