namespace Mu.Communications.Ipc.WebApi;

using System.Collections.Immutable;
using System.Text.Json.Serialization;

/// <content>Defines how validation failures appear in the response.</content>
public partial record Response<T>
{
    /// <summary>
    /// Describes one validation failure and the members it affects.
    /// </summary>
    public sealed record Failure
    {
        /// <summary>
        /// Gets the validation message.
        /// </summary>
        /// <value>The reason validation failed, if supplied.</value>
        [JsonRequired]
        public string? ErrorMessage { get; init; }

        /// <summary>
        /// Gets the members associated with this failure.
        /// </summary>
        /// <value>The names of the affected members, or an empty array for an object-level failure.</value>
        [JsonRequired]
        public ImmutableArray<string> MemberNames { get; init; } = [];
    }
}