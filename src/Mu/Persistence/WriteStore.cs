namespace Mu.Persistence;

using System.Collections.Immutable;
using Light.GuardClauses;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;
using Mu.Modelling.Behavior;
using Mu.Modelling.Services;
using Mu.Modelling.State;
using static Mu.Persistence.WriteStore_Resources;

/// <summary>
/// Persists aggregate changes by writing proposed facts to an event stream.
/// </summary>
/// <typeparam name="TAggregate">The aggregate whose history the store manages.</typeparam>
/// <typeparam name="TIdentity">The type of the aggregate identifier.</typeparam>
/// <param name="stream">The source of committed events and the destination for proposed facts.</param>
/// <param name="transform">The transform that applies historical facts to a fresh aggregate.</param>
public sealed class WriteStore<TAggregate, TIdentity>(IStream<TIdentity> stream, ITransform<TAggregate> transform)
    : IWriteStore<TAggregate, TIdentity>
    where TAggregate : Aggregate, new()
    where TIdentity : struct
{
    private readonly IStream<TIdentity> _stream = stream.MustNotBeNull(message: ConstructorStreamRequired);
    private readonly ITransform<TAggregate> _transform = transform.MustNotBeNull(message: ConstructorTransformRequired);

    /// <inheritdoc />
    public IDeliveryStore? Delivery => _stream as IDeliveryStore;

    /// <inheritdoc />
    public IIdempotencyStore? Idempotency => _stream as IIdempotencyStore;

    /// <inheritdoc />
    public async Task<TAggregate?> Get(TIdentity identity, ulong revision, CancellationToken cancellationToken)
    {
        // A default identity is a wildcard for stream queries, never a single aggregate.
        if (EqualityComparer<TIdentity>.Default.Equals(identity, default))
        {
            return default;
        }

        _ = revision.MustBePositive(message: GetRevisionRequired);

        ImmutableArray<Event> events = await _stream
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
        TAggregate aggregate = _transform.ApplyAll(new TAggregate(), facts);

        return aggregate with
        {
            Propositions = [],
            Revision = events[^1].Revision,
        };
    }

    /// <inheritdoc />
    public async Task<Revision> Save(TAggregate aggregate, TIdentity identity, CancellationToken cancellationToken)
    {
        _ = aggregate.MustNotBeNull(message: SaveAggregateRequired);

        if (!aggregate.HasChanges)
        {
            return aggregate.Revision;
        }

        _ = identity.MustNotBeDefault(message: SaveIdentityRequired);

        ulong number = checked(aggregate.Revision.Number + (ulong)aggregate.Propositions.Length);

        Task<DateTimeOffset> write = aggregate.Revision.Number == 0
            ? _stream.Initiate(aggregate.Propositions, identity, cancellationToken)
            : _stream.Append(aggregate.Propositions, identity, aggregate.Revision, cancellationToken);

        DateTimeOffset committedAt = await write.ConfigureAwait(false);

        return new Revision(committedAt, number);
    }
}