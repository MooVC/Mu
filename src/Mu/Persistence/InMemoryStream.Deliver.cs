namespace Mu.Persistence;

using System.Collections.Immutable;
using Light.GuardClauses;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;
using static Mu.Persistence.InMemoryStream_Resources;

public sealed partial class InMemoryStream<TIdentity>
{
    private readonly Dictionary<(string Name, Type Fact), Cursor> _cursors = [];

    /// <inheritdoc />
    public async Task<DeliveryStatus> Deliver(
        Subscription subscription,
        Func<Event, CancellationToken, Task> deliver,
        CancellationToken cancellationToken)
    {
        _ = subscription.MustNotBeNull(message: DeliverSubscriptionRequired);
        _ = deliver.MustNotBeNull(message: DeliverCallbackRequired);

        cancellationToken.ThrowIfCancellationRequested();

        if (Current is not null)
        {
            throw new InvalidOperationException(DeliverNestedTransactionInvalid);
        }

        Delivery? delivery = await ReserveDelivery(subscription, cancellationToken).ConfigureAwait(false);

        if (delivery is null)
        {
            return DeliveryStatus.Idle;
        }

        var execution = new Execution { Requests = new(StringComparer.Ordinal), Transaction = delivery.Changes };
        Exception? failure = null;
        _ambient.Value = execution;

        try
        {
            await deliver(delivery.Event, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error)
        {
            // A timeout inside a policy is a failure unless the delivery itself was canceled.
            failure = error;
        }
        finally
        {
            execution.Transaction = null;
            _ambient.Value = null;
        }

        // Even a canceled callback must release the subscription and any request keys it reserved.
        await _semaphore.WaitAsync(CancellationToken.None).ConfigureAwait(false);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Complete(subscription, delivery, execution.Requests, failure);
        }
        finally
        {
            delivery.Cursor.Busy = false;

            foreach (string key in execution.Requests.Keys)
            {
                _ = _active.TryRemove(key, out _);
            }

            execution.Requests.Clear();
            execution.Finished.SetResult();
            _ = _semaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task<ImmutableArray<DeadLetter>> GetDeadLetters(Subscription subscription, CancellationToken cancellationToken)
    {
        _ = subscription.MustNotBeNull(message: GetDeadLettersSubscriptionRequired);

        await _semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            return _cursors.TryGetValue((subscription.Name, subscription.Fact), out Cursor? cursor)
                ? [.. cursor.DeadLetters.Values]
                : [];
        }
        finally
        {
            _ = _semaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task<bool> Retry(Subscription subscription, long position, CancellationToken cancellationToken)
    {
        _ = subscription.MustNotBeNull(message: RetrySubscriptionRequired);
        _ = position.MustBePositive(message: RetryPositionRequired);

        await _semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (!_cursors.TryGetValue((subscription.Name, subscription.Fact), out Cursor? cursor) || !cursor.DeadLetters.Remove(position))
            {
                return false;
            }

            // Requeue only this position, leaving later successes acknowledged.
            cursor.Pending.Add(checked((int)position), default);

            return true;
        }
        finally
        {
            _ = _semaphore.Release();
        }
    }

    private DeliveryStatus Complete(Subscription subscription, Delivery delivery, Dictionary<string, Receipt?> requests, Exception? failure)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        Cursor cursor = delivery.Cursor;
        int position = delivery.Position;

        if (failure is null)
        {
            try
            {
                Commit(delivery.Changes);
            }
            catch (StreamConcurrencyException conflict)
            {
                failure = conflict;
            }
        }

        cursor.Offset = Math.Max(cursor.Offset, position);
        _ = cursor.Pending.Remove(position, out (int Attempts, DateTimeOffset Due) previous);

        if (failure is null)
        {
            foreach ((string key, Receipt? receipt) in requests)
            {
                if (receipt is not null)
                {
                    Record(key, receipt, now);
                }
            }

            return DeliveryStatus.Delivered;
        }

        int attempts = previous.Attempts + 1;

        if (attempts >= subscription.MaxAttempts)
        {
            Type error = failure.GetType();
            cursor.DeadLetters.Add(position, new DeadLetter(position, attempts, now, error.FullName ?? error.Name));

            return DeliveryStatus.DeadLettered;
        }

        DateTimeOffset due = subscription.RetryDelay <= DateTimeOffset.MaxValue - now
            ? now + subscription.RetryDelay
            : DateTimeOffset.MaxValue;

        cursor.Pending.Add(position, (attempts, due));

        return DeliveryStatus.Retrying;
    }

    private async Task<Delivery?> ReserveDelivery(Subscription subscription, CancellationToken cancellationToken)
    {
        await _semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            (string Name, Type Fact) key = (subscription.Name, subscription.Fact);

            if (!_cursors.TryGetValue(key, out Cursor? cursor))
            {
                cursor = new Cursor();
                _cursors.Add(key, cursor);
            }

            if (cursor.Busy)
            {
                return null;
            }

            int position;

            if (cursor.Pending.Count > 0)
            {
                KeyValuePair<int, (int Attempts, DateTimeOffset Due)> next = cursor.Pending.First();

                if (next.Value.Due > _timeProvider.GetUtcNow())
                {
                    return null;
                }

                position = next.Key;
            }
            else
            {
                int index = _events.FindIndex(cursor.Offset, stored => subscription.Fact.IsAbstract
                    ? subscription.Fact.IsInstanceOfType(stored.Event.Fact)
                    : stored.Event.Fact.GetType() == subscription.Fact);

                if (index < 0)
                {
                    cursor.Offset = _events.Count;

                    return null;
                }

                position = index + 1;
            }

            cursor.Busy = true;

            return new Delivery(cursor, position, _events[position - 1].Event, new Transaction(_events.Count, _revisions));
        }
        finally
        {
            _ = _semaphore.Release();
        }
    }
}