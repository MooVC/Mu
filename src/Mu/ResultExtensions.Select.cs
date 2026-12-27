namespace Mu;

using Light.GuardClauses;
using static Mu.ResultExtensions_Resources;

/// <summary>
/// Projects successful asynchronous results and runs continuations while preserving validation failures.
/// </summary>
public static partial class ResultExtensions
{
    extension<T>(Task<Result<T>> result)
        where T : notnull
    {
        /// <summary>
        /// Projects a successful result to a <see langword="new"/> value.
        /// </summary>
        /// <typeparam name="TResult">The type produced by the projection.</typeparam>
        /// <param name="success">The projection to apply to the successful value.</param>
        /// <returns>The projected success or the original validation failures.</returns>
        public async Task<Result<TResult>> Select<TResult>(Func<T, TResult> success)
            where TResult : notnull
        {
            _ = result.MustNotBeNull(message: SelectResultRequired);
            _ = success.MustNotBeNull(message: SelectSuccessRequired);

            Result<T> value = await result.ConfigureAwait(false);

            return value.Select(success);
        }

        /// <summary>
        /// Projects a successful result to a <see langword="new"/> value using an asynchronous selector.
        /// </summary>
        /// <typeparam name="TResult">The type produced by the projection.</typeparam>
        /// <param name="success">The projection to apply to the successful value.</param>
        /// <returns>The projected success or the original validation failures.</returns>
        public async Task<Result<TResult>> Select<TResult>(Func<T, Task<TResult>> success)
            where TResult : notnull
        {
            _ = result.MustNotBeNull(message: SelectResultRequired);
            _ = success.MustNotBeNull(message: SelectSuccessRequired);

            Result<T> value = await result.ConfigureAwait(false);

            return await value
                .Select(success)
                .ConfigureAwait(false);
        }
    }
}