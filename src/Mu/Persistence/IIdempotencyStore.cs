namespace Mu.Persistence;

/// <summary>
/// Coordinates a mutation with its durable or in-memory result in the same store as its facts.
/// </summary>
public interface IIdempotencyStore
{
    /// <summary>
    /// Replays an existing result or executes the mutation once and commits its result with its facts.
    /// </summary>
    /// <param name="request">The operation key, payload fingerprint and retention policy.</param>
    /// <param name="execute">The mutation to invoke when the key is unclaimed.</param>
    /// <param name="cancellationToken">A token that can cancel the wait or uncommitted execution.</param>
    /// <typeparam name="TResult">The successful response type.</typeparam>
    /// <returns>The recorded result, including any validation failures.</returns>
    /// <exception cref="IdempotencyConflictException">The key was already used with a different payload.</exception>
    Task<Result<TResult>> Execute<TResult>(
        IdempotencyRequest request,
        Func<CancellationToken, Task<Result<TResult>>> execute,
        CancellationToken cancellationToken)
        where TResult : notnull;
}