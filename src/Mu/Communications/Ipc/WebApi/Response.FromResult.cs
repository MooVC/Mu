namespace Mu.Communications.Ipc.WebApi;

using Ardalis.GuardClauses;
using static Mu.Communications.Ipc.WebApi.Response_Resources;

/// <summary>
/// Creates serializable Web API response contracts.
/// </summary>
public static class Response
{
    /// <summary>
    /// Creates a serializable response from an application result.
    /// </summary>
    /// <typeparam name="T">The successful response value.</typeparam>
    /// <param name="result">The application result.</param>
    /// <returns>The serializable response.</returns>
    public static Response<T> FromResult<T>(Result<T> result)
        where T : notnull
    {
        _ = Guard.Against.Null(result, message: FromResultResultRequired);

        if (result.IsSuccessful)
        {
            return new() { IsSuccessful = true, Value = result.Value };
        }

        return new()
        {
            Failures =
            [
                .. result.Failures.Select(failure => new Response<T>.Failure
                {
                    ErrorMessage = failure.ErrorMessage,
                    MemberNames = [.. failure.MemberNames],
                }),
            ],
        };
    }
}