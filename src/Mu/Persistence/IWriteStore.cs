namespace Mu.Persistence;

using Mu.Communications.PubSub;
using Mu.Modelling.State;

/// <summary>
/// Provides aggregate persistence operations backed by an event stream.
/// </summary>
/// <typeparam name="TAggregate">The aggregate type being stored.</typeparam>
/// <typeparam name="TIdentity">The aggregate identity type.</typeparam>
public interface IWriteStore<TAggregate, TIdentity>
    where TAggregate : Aggregate
    where TIdentity : struct
{
    /// <summary>
    /// Gets the delivery coordinator, or null when the store does not support reliable subscriptions.
    /// </summary>
    /// <value>The coordinator that tracks delivery for each subscription, or <see langword="null"/> if unsupported.</value>
    IDeliveryStore? Delivery => this as IDeliveryStore;

    /// <summary>
    /// Gets the transaction coordinator for this store, or null when the store does not support request replay.
    /// </summary>
    /// <value>The coordinator that commits mutation results with their facts, or <see langword="null"/> if unsupported.</value>
    IIdempotencyStore? Idempotency => this as IIdempotencyStore;

    /// <summary>
    /// Rehydrates an aggregate instance at the requested revision.
    /// </summary>
    /// <param name="identity">The identifier of the aggregate stream.</param>
    /// <param name="revision">The highest revision to include when replaying the stream.</param>
    /// <param name="cancellationToken">A token that can cancel the operation.</param>
    /// <returns>The aggregate at the last matching revision, or <see langword="null"/> for a default identity or an empty history.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The revision is zero for a specified identity.</exception>
    Task<TAggregate?> Get(TIdentity identity, ulong revision, CancellationToken cancellationToken);

    /// <summary>
    /// Persists proposed facts and returns the revision of the last committed fact.
    /// </summary>
    /// <remarks>
    /// Built-in providers publish each fact as an event when the enclosing transaction commits.
    /// If there are no pending facts, returns the aggregate's existing revision without writing to the stream.
    /// </remarks>
    /// <param name="aggregate">The aggregate containing the proposed facts.</param>
    /// <param name="identity">The identifier of the aggregate stream.</param>
    /// <param name="cancellationToken">A token that can cancel the operation.</param>
    /// <returns>The revision after committing the batch, or the existing revision if there are no changes.</returns>
    /// <exception cref="ArgumentNullException">The aggregate is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The identity is the default value and the aggregate has pending facts.</exception>
    /// <exception cref="StreamConcurrencyException">Another writer created the stream or changed its revision.</exception>
    Task<Revision> Save(TAggregate aggregate, TIdentity identity, CancellationToken cancellationToken);
}