namespace Mu.Communications.Ipc.WebApi;

using System.Collections.Immutable;
using System.Text.Json.Serialization;

/// <summary>
/// Represents the JSON contract for a Web API result without evaluating inactive result properties.
/// </summary>
/// <typeparam name="T">The successful response value.</typeparam>
public partial record Response<T>
{
    public sealed record Failure
    {
        /// <summary>
        /// Gets the validation message.
        /// </summary>
        [JsonRequired]
        public string? ErrorMessage { get; init; }

        /// <summary>
        /// Gets the members associated with this failure.
        /// </summary>
        [JsonRequired]
        public ImmutableArray<string> MemberNames { get; init; } = [];
    }
}