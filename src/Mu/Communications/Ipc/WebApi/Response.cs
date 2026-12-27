namespace Mu.Communications.Ipc.WebApi;

using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using static Mu.Communications.Ipc.WebApi.Response_Resources;

/// <summary>
/// Represents the JSON contract for a Web API result without evaluating inactive result properties.
/// </summary>
/// <typeparam name="T">The successful response value.</typeparam>
public sealed partial record Response<T>
    where T : notnull
{
    /// <summary>
    /// Gets the validation failures associated with an unsuccessful response.
    /// </summary>
    /// <value>The validation errors, or an empty array for a successful response.</value>
    [JsonRequired]
    public ImmutableArray<Failure> Failures { get; init; } = [];

    /// <summary>
    /// Gets a value indicating whether the response is successful.
    /// </summary>
    /// <value><see langword="true"/> if the response carries a successful result.</value>
    [JsonRequired]
    public bool IsSuccessful { get; init; }

    /// <summary>
    /// Gets the successful response value.
    /// </summary>
    /// <value>The result of the use case when <see cref="IsSuccessful"/> is <see langword="true"/>.</value>
    [JsonRequired]
    public T? Value { get; init; }

    /// <summary>
    /// Restores the application result represented by this response.
    /// </summary>
    /// <returns>The application result.</returns>
    public Result<T> ToResult()
    {
        if (IsSuccessful && Value is not null && Failures.IsDefaultOrEmpty)
        {
            return Value;
        }

        if (!IsSuccessful && !Failures.IsDefaultOrEmpty && Failures.All(failure => failure is not null && !failure.MemberNames.IsDefault))
        {
            return (ImmutableArray<ValidationResult>)[.. Failures.Select(failure => new ValidationResult(failure.ErrorMessage, failure.MemberNames))];
        }

        throw new InvalidOperationException(ToResultResponseInvalid);
    }
}