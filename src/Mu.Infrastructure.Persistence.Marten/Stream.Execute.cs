namespace Mu.Infrastructure.Persistence.Marten;

using System.Data;
using global::Marten;
using global::Marten.Services;
using global::Marten.Storage;
using JasperFx.Events;
using Light.GuardClauses;
using Mu.Persistence;
using Npgsql;
using static Mu.Infrastructure.Persistence.Marten.Stream_Resources;

public sealed partial class Stream<TAggregate, TIdentity>
{
    /// <inheritdoc />
    /// <remarks>
    /// PostgreSQL serializes executions for the same key across hosts. Only changes made through this
    /// stream instance participate in the transaction. Validation failures retain just the result.
    /// </remarks>
    /// <exception cref="InvalidOperationException">The operation invoked another execution on this stream.</exception>
    public async Task<Result<TResult>> Execute<TResult>(
        IdempotencyRequest request,
        Func<CancellationToken, Task<Result<TResult>>> execute,
        CancellationToken cancellationToken)
        where TResult : notnull
    {
        _ = request.MustNotBeNull(message: ExecuteRequestRequired);
        _ = execute.MustNotBeNull(message: ExecuteCallbackRequired);

        cancellationToken.ThrowIfCancellationRequested();

        if (_transaction.Value is not null)
        {
            throw new InvalidOperationException(ExecuteNestedOperationInvalid);
        }

        if (_delivery.Value is { } delivery)
        {
            // A policy may handle the exception and continue. Its failed child request must leave no changes.
            const string savepoint = "mu_request";
            await delivery.SaveAsync(savepoint, cancellationToken).ConfigureAwait(false);

            Result<TResult> response;

            try
            {
                response = await ExecuteRequest(delivery, request, execute, cancellationToken).ConfigureAwait(false);

                cancellationToken.ThrowIfCancellationRequested();
            }
            catch
            {
                await delivery.RollbackAsync(savepoint, CancellationToken.None).ConfigureAwait(false);

                throw;
            }

            await delivery.ReleaseAsync(savepoint, CancellationToken.None).ConfigureAwait(false);

            return response;
        }

        // Let Marten apply its configured schema policy before reserving a connection for the callback.
        IMartenDatabase database = _store.Storage.Database;
        await database.EnsureStorageExistsAsync(typeof(IdempotencyReceipt), cancellationToken).ConfigureAwait(false);
        await database.EnsureStorageExistsAsync(typeof(IEvent), cancellationToken).ConfigureAwait(false);

        await using NpgsqlConnection connection = database.CreateConnection();
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        // A waiter must see the previous owner's receipt in the statement following the lock.
        await using NpgsqlTransaction transaction = await connection
            .BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken)
            .ConfigureAwait(false);

        Result<TResult> result = await ExecuteRequest(transaction, request, execute, cancellationToken).ConfigureAwait(false);

        cancellationToken.ThrowIfCancellationRequested();

        // Once COMMIT is sent, cancellation must not turn a committed operation into a reported cancellation.
        await transaction.CommitAsync(CancellationToken.None).ConfigureAwait(false);

        return result;
    }

    private static async Task<DateTimeOffset> Expiry(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        TimeSpan duration,
        CancellationToken cancellationToken)
    {
        await using var clock = new NpgsqlCommand("SELECT clock_timestamp()", connection, transaction);
        DateTimeOffset completed = (DateTime)(await clock.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;

        return duration >= DateTimeOffset.MaxValue - completed ? DateTimeOffset.MaxValue : completed + duration;
    }

    private static async Task<DateTimeOffset> Lock(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string key,
        CancellationToken cancellationToken)
    {
        // Hash collisions can only serialize unrelated callers. The document lookup uses the full key.
        const string sql = "SELECT clock_timestamp() FROM pg_advisory_xact_lock(hashtextextended($1, 0))";
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        _ = command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = key });

        return (DateTime)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }

    private async Task<Result<TResult>> ExecuteRequest<TResult>(
        NpgsqlTransaction transaction,
        IdempotencyRequest request,
        Func<CancellationToken, Task<Result<TResult>>> execute,
        CancellationToken cancellationToken)
        where TResult : notnull
    {
        NpgsqlConnection connection = transaction.Connection!;
        string key = string.Concat(_store.Options.Events.DatabaseSchemaName, ":", _keys.Prefix, request.Key);
        DateTimeOffset now = await Lock(connection, transaction, key, cancellationToken).ConfigureAwait(false);
        await using IDocumentSession session = _store.LightweightSession(SessionOptions.ForTransaction(transaction, shouldAutoCommit: false));
        IdempotencyReceipt? receipt = await session.LoadAsync<IdempotencyReceipt>(key, cancellationToken).ConfigureAwait(false);

        if (receipt is not null && (receipt.ExpiresAt is null || receipt.ExpiresAt > now))
        {
            if (!string.Equals(receipt.Fingerprint, request.Fingerprint, StringComparison.Ordinal))
            {
                throw new IdempotencyConflictException(request.Identity);
            }

            return IdempotencyResult.Deserialize<TResult>(receipt.Data);
        }

        Result<TResult> result = await Invoke(transaction, execute, cancellationToken).ConfigureAwait(false);
        string data = IdempotencyResult.Serialize(result);

        DateTimeOffset? expiresAt = request.Retention is TimeSpan duration
            ? await Expiry(connection, transaction, duration, cancellationToken).ConfigureAwait(false)
            : null;

        session.Store(new IdempotencyReceipt(key, request.Fingerprint, data, expiresAt));
        await session.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return result;
    }

    private async Task<Result<TResult>> Invoke<TResult>(
        NpgsqlTransaction transaction,
        Func<CancellationToken, Task<Result<TResult>>> execute,
        CancellationToken cancellationToken)
        where TResult : notnull
    {
        const string savepoint = "mu_execute";
        await transaction.SaveAsync(savepoint, cancellationToken).ConfigureAwait(false);

        try
        {
            _transaction.Value = transaction;
            Result<TResult> result = await execute(cancellationToken).ConfigureAwait(false);

            cancellationToken.ThrowIfCancellationRequested();

            _ = result.MustNotBeNull(message: InvokeResultRequired);

            if (!result.IsSuccessful)
            {
                // Keep the lock acquired before the savepoint and discard only provisional facts.
                await transaction.RollbackAsync(savepoint, cancellationToken).ConfigureAwait(false);
            }

            return result;
        }
        finally
        {
            _transaction.Value = null;
        }
    }
}