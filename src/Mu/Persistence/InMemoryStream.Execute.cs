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

        if (Current is not null)
        {
            throw new InvalidOperationException(ExecuteNestedRequestInvalid);
        }

        var execution = new Execution();
        Receipt? previous = await Reserve(request.Key, execution, cancellationToken).ConfigureAwait(false);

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

            string data = IdempotencyResult.Serialize(result);

            await _semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);

            try
            {
                Commit(request, data, result.IsSuccessful ? transaction : null);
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
            _ambient.Value = null;
            _ = _active.TryRemove(request.Key, out _);
            execution.Finished.SetResult();
        }
    }

    private void Commit(IdempotencyRequest request, string data, Transaction? transaction)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();

        if (transaction is not null)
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

        _receipts.Add(request.Key, new Receipt(request.Fingerprint, data));

        if (request.Retention is TimeSpan retention && retention <= DateTimeOffset.MaxValue - now)
        {
            _expirations.Enqueue(request.Key, now + retention);
        }
    }

    private async Task<Receipt?> Reserve(string key, Execution execution, CancellationToken cancellationToken)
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

    private sealed record Receipt(string Fingerprint, string Data);

    private sealed class Execution
    {
        internal TaskCompletionSource Finished { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal Transaction? Transaction { get; set; }
    }

    private sealed class Transaction(int offset, ImmutableDictionary<TIdentity, ulong> revisions)
    {
        internal List<StoredEvent> Events { get; } = [];

        internal int Offset { get; } = offset;

        internal ImmutableDictionary<TIdentity, ulong> Revisions { get; set; } = revisions;
    }
}