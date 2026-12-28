namespace Mu.Communications.PubSub;

using System.Collections.Immutable;
using Mu.Communications.Messaging;

/// <summary>
/// Coordinates delivery from the published event log. Each subscription owns independent progress.
/// </summary>
public interface IDeliveryStore
{
    /// <summary>
    /// Delivers at most one matching event, committing successful work in this store together with its receipt.
    /// A failed attempt rolls back that work. Cancellation leaves the event pending.
    /// </summary>
    /// <param name="subscription">The consumer, fact type and retry settings.</param>
    /// <param name="deliver">The callback to await before acknowledging the event.</param>
    /// <param name="cancellationToken">A token that can cancel delivery.</param>
    /// <returns>The outcome of this delivery attempt.</returns>
    Task<DeliveryStatus> Deliver(Subscription subscription, Func<Event, CancellationToken, Task> deliver, CancellationToken cancellationToken);

    /// <summary>
    /// Lists the events that exhausted their delivery attempts.
    /// </summary>
    /// <param name="subscription">The subscription to inspect.</param>
    /// <param name="cancellationToken">A token that can cancel the query.</param>
    /// <returns>The outstanding dead letters in position order.</returns>
    Task<ImmutableArray<DeadLetter>> GetDeadLetters(Subscription subscription, CancellationToken cancellationToken);

    /// <summary>
    /// Makes one dead letter eligible for delivery again, resetting its attempt count.
    /// </summary>
    /// <param name="subscription">The subscription to retry.</param>
    /// <param name="position">The position reported by the dead letter.</param>
    /// <param name="cancellationToken">A token that can cancel the operation.</param>
    /// <returns>Whether a dead letter was requeued.</returns>
    Task<bool> Retry(Subscription subscription, long position, CancellationToken cancellationToken);
}