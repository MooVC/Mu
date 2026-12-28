namespace Mu.Infrastructure.Persistence.Marten;

using System.Collections.Immutable;
using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using global::Marten;
using global::Marten.Services;
using global::Marten.Storage;
using JasperFx.Events;
using Light.GuardClauses;
using MooVC;
using Mu.Communications.PubSub;
using Mu.Modelling.Behavior;
using Npgsql;
using NpgsqlTypes;
using static Mu.Infrastructure.Persistence.Marten.Stream_Resources;
using Event = Mu.Communications.Messaging.Event;

public sealed partial class Stream<TAggregate, TIdentity>
{
    /// <inheritdoc />
    /// <remarks>
    /// PostgreSQL serializes delivery per subscription. Writes and idempotent requests made through this
    /// stream instance join the delivery transaction. External effects require their own deduplication.
    /// </remarks>
    public async Task<DeliveryStatus> Deliver(
        Subscription subscription,
        Func<Event, CancellationToken, Task> deliver,
        CancellationToken cancellationToken)
    {
        _ = subscription.MustNotBeNull(message: DeliverSubscriptionRequired);
        _ = deliver.MustNotBeNull(message: DeliverCallbackRequired);

        cancellationToken.ThrowIfCancellationRequested();

        EnsureDeliveryAllowed();
        string scope = DeliveryScope(subscription, out string? alias);
        IMartenDatabase database = _store.Storage.Database;
        await database.EnsureStorageExistsAsync(typeof(DeliveryReceipt), cancellationToken).ConfigureAwait(false);
        await database.EnsureStorageExistsAsync(typeof(IdempotencyReceipt), cancellationToken).ConfigureAwait(false);
        await database.EnsureStorageExistsAsync(typeof(IEvent), cancellationToken).ConfigureAwait(false);

        await using NpgsqlConnection connection = database.CreateConnection();
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using NpgsqlTransaction transaction = await connection
            .BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken)
            .ConfigureAwait(false);

        DateTimeOffset? now = await TryLock(transaction, scope, cancellationToken).ConfigureAwait(false);

        if (now is null)
        {
            return DeliveryStatus.Idle;
        }

        await using IDocumentSession session = _store.LightweightSession(SessionOptions.ForTransaction(transaction, shouldAutoCommit: false));
        long? position = await NextPosition(transaction, scope, alias, session.TenantId, cancellationToken).ConfigureAwait(false);

        if (position is null)
        {
            return DeliveryStatus.Idle;
        }

        string key = DeliveryReceipt.Key(scope, position.Value);
        DeliveryReceipt? previous = await session.LoadAsync<DeliveryReceipt>(key, cancellationToken).ConfigureAwait(false);

        // A delayed retry holds its place ahead of subsequent facts.
        if (previous?.Due > now)
        {
            return DeliveryStatus.Idle;
        }

        int attempt = (previous?.Attempts ?? 0) + 1;
        var receipt = new DeliveryReceipt(scope, position.Value, attempt, now.Value);
        const string savepoint = "mu_delivery";
        await transaction.SaveAsync(savepoint, cancellationToken).ConfigureAwait(false);

        try
        {
            _delivery.Value = transaction;

            IReadOnlyList<IEvent> rows = await session.Events.QueryAllRawEvents()
                .Where(item => item.Sequence == position.Value)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            Event message = Read(rows, new(), cancellationToken).Single();
            await deliver(message, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Discard the policy's writes and any nested request receipts before recording this attempt.
            await transaction.RollbackAsync(savepoint, cancellationToken).ConfigureAwait(false);
            DateTimeOffset failed = await Expiry(connection, transaction, TimeSpan.Zero, cancellationToken).ConfigureAwait(false);

            receipt = receipt with
            {
                Timestamp = failed,
                Error = error.GetType().FullName ?? error.GetType().Name,
                Due = attempt < subscription.MaxAttempts ? failed + subscription.RetryDelay : null,
            };
        }
        finally
        {
            _delivery.Value = null;
        }

        session.Store(receipt);
        await CommitDelivery(session, transaction, cancellationToken).ConfigureAwait(false);

        return receipt switch
        {
            { Error: null } => DeliveryStatus.Delivered,
            { Due: null } => DeliveryStatus.DeadLettered,
            _ => DeliveryStatus.Retrying,
        };
    }

    /// <inheritdoc />
    public async Task<ImmutableArray<DeadLetter>> GetDeadLetters(Subscription subscription, CancellationToken cancellationToken)
    {
        _ = subscription.MustNotBeNull(message: DeliverSubscriptionRequired);

        cancellationToken.ThrowIfCancellationRequested();

        string scope = DeliveryScope(subscription, out _);
        await using IQuerySession session = OpenQuery();

        IReadOnlyList<DeliveryReceipt> failed = await session.Query<DeliveryReceipt>()
            .Where(item => item.Scope == scope && item.Error != null && item.Due == null)
            .OrderBy(item => item.Position)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return [.. failed.Select(item => new DeadLetter(item.Position, item.Attempts, item.Timestamp, item.Error!))];
    }

    /// <inheritdoc />
    public async Task<bool> Retry(Subscription subscription, long position, CancellationToken cancellationToken)
    {
        _ = subscription.MustNotBeNull(message: DeliverSubscriptionRequired);
        _ = position.MustBePositive(message: RetryPositionRequired);

        cancellationToken.ThrowIfCancellationRequested();

        EnsureDeliveryAllowed();
        string scope = DeliveryScope(subscription, out _);
        IMartenDatabase database = _store.Storage.Database;
        await database.EnsureStorageExistsAsync(typeof(DeliveryReceipt), cancellationToken).ConfigureAwait(false);

        await using NpgsqlConnection connection = database.CreateConnection();
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using NpgsqlTransaction transaction = await connection
            .BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken)
            .ConfigureAwait(false);

        _ = await Lock(connection, transaction, scope, cancellationToken).ConfigureAwait(false);
        await using IDocumentSession session = _store.LightweightSession(SessionOptions.ForTransaction(transaction, shouldAutoCommit: false));
        string key = DeliveryReceipt.Key(scope, position);
        DeliveryReceipt? receipt = await session.LoadAsync<DeliveryReceipt>(key, cancellationToken).ConfigureAwait(false);

        if (receipt is not { Due: null, Error: not null })
        {
            return false;
        }

        session.Delete<DeliveryReceipt>(key);
        await CommitDelivery(session, transaction, cancellationToken).ConfigureAwait(false);

        return true;
    }

    private static async Task CommitDelivery(IDocumentSession session, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await session.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        cancellationToken.ThrowIfCancellationRequested();

        await transaction.CommitAsync(CancellationToken.None).ConfigureAwait(false);
    }

    private static async Task<DateTimeOffset?> TryLock(NpgsqlTransaction transaction, string scope, CancellationToken cancellationToken)
    {
        const string sql = "SELECT clock_timestamp() WHERE pg_try_advisory_xact_lock(hashtextextended($1, 0))";
        await using var command = new NpgsqlCommand(sql, transaction.Connection, transaction);
        _ = command.Parameters.AddWithValue(scope);
        object? value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);

        return value is DateTime time ? time : null;
    }

    private string DeliveryScope(Subscription subscription, out string? alias)
    {
        // A JSON null distinguishes the whole category from every concrete alias without changing existing scopes.
        if (subscription.Fact == typeof(Fact<TAggregate>))
        {
            alias = null;
        }
        else if (!_aliases.TryGetValue(subscription.Fact, out alias))
        {
            throw new ArgumentException(DeliverFactUnregistered.Format(subscription.Fact), nameof(subscription));
        }

        string?[] fields = [_store.Options.Events.DatabaseSchemaName, _keys.Prefix, subscription.Name, alias];

        return Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(fields)));
    }

    private void EnsureDeliveryAllowed()
    {
        if (Current is not null)
        {
            throw new InvalidOperationException(DeliverNestedOperationInvalid);
        }
    }

    private async Task<long?> NextPosition(
        NpgsqlTransaction transaction,
        string scope,
        string? alias,
        string tenant,
        CancellationToken cancellationToken)
    {
        // A sequence is reserved before commit. Test individual receipts so a late commit below a
        // previously delivered position stays eligible. Only the next sequence crosses the wire.
        string sql = $"""
            SELECT e.seq_id
            FROM {_store.Options.Schema.ForEvents()} e
            WHERE starts_with(e.stream_id, $2)
              AND ($3 IS NULL OR coalesce(e.data ->> 'Alias', e.data ->> 'alias') = $3)
              AND e.tenant_id = $4
              AND e.is_archived IS NOT TRUE AND e.is_skipped IS NOT TRUE
              AND NOT EXISTS (
                  SELECT 1
                  FROM {_store.Options.Schema.For<DeliveryReceipt>()} r
                  WHERE r.id = $1 || ':' || e.seq_id::text
                    AND coalesce(r.data ->> 'Due', r.data ->> 'due') IS NULL
              )
            ORDER BY e.seq_id
            LIMIT 1
            """;

        await using var command = new NpgsqlCommand(sql, transaction.Connection, transaction);
        _ = command.Parameters.AddWithValue(scope);
        _ = command.Parameters.AddWithValue(_keys.Prefix);
        _ = command.Parameters.AddWithValue(NpgsqlDbType.Text, (object?)alias ?? DBNull.Value);
        _ = command.Parameters.AddWithValue(tenant);
        object? value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);

        return value as long?;
    }
}