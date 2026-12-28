namespace Mu.Persistence;

using System.Collections.Concurrent;
using System.Collections.Immutable;
using Light.GuardClauses;
using MooVC;
using static Mu.Persistence.InMemoryStream_Resources;

public sealed partial class InMemoryStream<TIdentity>
{
    private readonly ConcurrentDictionary<string, Execution> _active = new(StringComparer.Ordinal);
    private readonly AsyncLocal<Execution?> _ambient = new();
    private readonly PriorityQueue<string, DateTimeOffset> _expirations = new();
    private readonly Dictionary<string, Receipt> _receipts = new(StringComparer.Ordinal);

    private Transaction? Current
    {
        get
        {
            if (_ambient.Value is not { } execution)
            {
                return null;
            }

            // Child tasks can inherit this context, but must not retain or use a closed transaction.
            return execution.Transaction ?? throw new InvalidOperationException(ExecuteTransactionClosed);
        }
    }

    /// <inheritdoc />
    public async Task<Result<TResult>> Execute<TResult>(
        IdempotencyRequest request,
        Func<CancellationToken, Task<Result<TResult>>> execute,
        CancellationToken cancellationToken)
        where TResult : notnull
    {
        _ = request.MustNotBeNull(message: ExecuteRequestRequired);
        _ = execute.MustNotBeNull(message: ExecuteCallbackRequired);

        cancellationToken.ThrowIfCancellationRequested();

        Execution? delivery = _ambient.Value;

        if (Current is not null && delivery?.Requests is null)
        {
            throw new InvalidOperationException(ExecuteNestedRequestInvalid);
        }

        var execution = new Execution();
        Receipt? previous = await Reserve(request.Key, execution, delivery, cancellationToken).ConfigureAwait(false);

        if (previous is not null)
        {
            if (previous.Fingerprint != request.Fingerprint)
            {
                throw new IdempotencyConflictException(request.Identity);
            }

            return IdempotencyResult.Deserialize<TResult>(previous.Data);
        }

        _ambient.Value = execution;

        try
        {
            Result<TResult> result = await execute(cancellationToken).ConfigureAwait(false);
            Transaction? transaction = execution.Transaction;
            execution.Transaction = null;

            cancellationToken.ThrowIfCancellationRequested();

            var receipt = new Receipt(request.Fingerprint, IdempotencyResult.Serialize(result), request.Retention);

            await _semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);

            try
            {
                if (delivery is null)
                {
                    DateTimeOffset now = _timeProvider.GetUtcNow();

                    if (result.IsSuccessful)
                    {
                        Commit(transaction!);
                    }

                    Record(request.Key, receipt, now);
                }
                else
                {
                    Stage(delivery, request.Key, receipt, result.IsSuccessful ? transaction : null);
                }
            }
            finally
            {
                _ = _semaphore.Release();
            }

            return result;
        }
        finally
        {
            execution.Transaction = null;
            _ambient.Value = delivery;

            if (delivery is null)
            {
                _ = _active.TryRemove(request.Key, out _);
                execution.Finished.SetResult();
            }
        }
    }

    private static void Stage(Execution delivery, string key, Receipt receipt, Transaction? changes)
    {
        Transaction transaction = delivery.Transaction ?? throw new InvalidOperationException(ExecuteTransactionClosed);

        if (changes is not null)
        {
            if (changes.InitialCount != transaction.Events.Count)
            {
                throw new StreamConcurrencyException(ExecuteConcurrentChangesInvalid);
            }

            transaction.Events = changes.Events;
            transaction.Revisions = changes.Revisions;
        }

        delivery.Requests![key] = receipt;
    }

    private void Commit(Transaction transaction)
    {
        // Validate every affected stream before publishing any part of the batch.
        ImmutableDictionary<TIdentity, ulong> revisions = _revisions;

        foreach (StoredEvent stored in transaction.Events)
        {
            ulong current = revisions.GetValueOrDefault(stored.Identity);
            ulong expected = stored.Revision - 1;

            if (current != expected)
            {
                throw new StreamConcurrencyException(AppendRevisionMatchRequired.Format(stored.Identity, current, expected));
            }

            revisions = revisions.SetItem(stored.Identity, stored.Revision);
        }

        _events.AddRange(transaction.Events);
        _revisions = revisions;
    }

    private void Record(string key, Receipt receipt, DateTimeOffset now)
    {
        _receipts.Add(key, receipt);

        if (receipt.Retention is TimeSpan retention && retention <= DateTimeOffset.MaxValue - now)
        {
            _expirations.Enqueue(key, now + retention);
        }
    }

    private async Task<Receipt?> Reserve(string key, Execution execution, Execution? delivery, CancellationToken cancellationToken)
    {
        while (true)
        {
            await _semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
            Execution owner;

            try
            {
                DateTimeOffset now = _timeProvider.GetUtcNow();

                while (_expirations.TryPeek(out _, out DateTimeOffset expires) && expires <= now)
                {
                    _ = _receipts.Remove(_expirations.Dequeue());
                }

                if (_receipts.TryGetValue(key, out Receipt? previous))
                {
                    return previous;
                }

                if (delivery is not null)
                {
                    return ReserveNested(key, execution, delivery);
                }

                owner = _active.GetOrAdd(key, execution);

                if (owner == execution)
                {
                    // An append-only list lets the transaction read a stable prefix without copying the history.
                    execution.Transaction = new Transaction(_events.Count, _revisions);
                    return null;
                }
            }
            finally
            {
                _ = _semaphore.Release();
            }

            // A failed owner leaves no receipt, so the first waiter can retry.
            await owner.Finished.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private Receipt? ReserveNested(string key, Execution execution, Execution delivery)
    {
        Transaction transaction = delivery.Transaction ?? throw new InvalidOperationException(ExecuteTransactionClosed);

        if (delivery.Requests!.TryGetValue(key, out Receipt? previous))
        {
            return previous ?? throw new StreamConcurrencyException(ExecuteConcurrentRequestInvalid);
        }

        // A delivery can reserve multiple keys. Waiting for another owner here could deadlock two policies.
        if (!_active.TryAdd(key, delivery))
        {
            throw new StreamConcurrencyException(ExecuteConcurrentRequestInvalid);
        }

        delivery.Requests.Add(key, null);
        execution.Transaction = new Transaction(transaction.Offset, transaction.Revisions, transaction.Events);

        return null;
    }
}