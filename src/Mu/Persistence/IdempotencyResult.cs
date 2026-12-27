namespace Mu.Persistence;

using System.Text.Json;
using Light.GuardClauses;
using static Mu.Persistence.IdempotencyResult_Resources;

/// <summary>
/// Converts a mutation result to a transport-independent receipt without storing the attempt's trace ledger.
/// </summary>
public static class IdempotencyResult
{
    private static readonly JsonSerializerOptions _options = new() { IncludeFields = true };

    /// <summary>Reconstructs the recorded success or validation failures.</summary>
    /// <param name="data">The serialized result.</param>
    /// <typeparam name="TResult">The successful response type.</typeparam>
    /// <returns>The original mutation result.</returns>
    public static Result<TResult> Deserialize<TResult>(string data)
        where TResult : notnull
    {
        _ = data.MustNotBeNullOrWhiteSpace(message: DeserializeDataRequired);

        Result.Contract<JsonElement>? contract = JsonSerializer.Deserialize<Result.Contract<JsonElement>>(data, _options);

        if (contract is null || contract.IsSuccessful != contract.Failures.IsEmpty || contract.Failures.Any(failure => failure is null))
        {
            throw new JsonException(ResultInvalid);
        }

        if (contract.IsSuccessful)
        {
            return contract.Value.Deserialize<TResult>(_options) ?? throw new JsonException(ResultInvalid);
        }

        return new Result.Contract<TResult> { Failures = contract.Failures };
    }

    /// <summary>Snapshots a result and verifies that it can be replayed before the transaction commits.</summary>
    /// <param name="result">The completed mutation result.</param>
    /// <typeparam name="TResult">The successful response type.</typeparam>
    /// <returns>A JSON representation of the successful value or validation errors.</returns>
    public static string Serialize<TResult>(Result<TResult> result)
        where TResult : notnull
    {
        _ = result.MustNotBeNull(message: SerializeResultRequired);
        JsonElement snapshot = Snapshot(result);
        string data = snapshot.GetRawText();
        Result<TResult> replay = Deserialize<TResult>(data);

        if (!JsonElement.DeepEquals(snapshot, Snapshot(replay)))
        {
            throw new JsonException(ResultInvalid);
        }

        return data;
    }

    private static JsonElement Snapshot<TResult>(Result<TResult> result)
        where TResult : notnull
    {
        Result.Contract<TResult> contract = result;

        // A failed operation has no value. A default struct may itself be an invalid domain identity.
        return result.IsSuccessful
            ? JsonSerializer.SerializeToElement(contract, _options)
            : JsonSerializer.SerializeToElement(new Result.Contract<object> { Failures = contract.Failures }, _options);
    }
}