namespace Mu;

using Light.GuardClauses;
using static Mu.ResultExtensions_Resources;

/// <content>Runs a continuation after a successful asynchronous operation.</content>
public static partial class ResultExtensions
{
    extension<T>(Task<Result<T>> result)
        where T : notnull
    {
        /// <summary>
        /// Executes an asynchronous action when the result is successful.
        /// </summary>
        /// <param name="success">The asynchronous action to run with the successful value.</param>
        /// <returns>The original result after the action completes, or the failure without running the action.</returns>
        public async Task<Result<T>> Then(Func<T, Task> success)
        {
            _ = result.MustNotBeNull(message: ThenResultRequired);
            _ = success.MustNotBeNull(message: ThenSuccessRequired);

            Result<T> value = await result.ConfigureAwait(false);

            return await value
                .When(success: success)
                .ConfigureAwait(false);
        }
    }
}