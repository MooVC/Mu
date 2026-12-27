namespace Mu;

using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Light.GuardClauses;
using ProtoBuf;
using static Mu.Failure_Resources;

public static partial class Result
{
    /// <summary>
    /// Stores the parts of a validation error needed to reconstruct it after deserialization.
    /// </summary>
    [ProtoContract]
    internal sealed record Failure
    {
        /// <summary>
        /// Gets the validation message.
        /// </summary>
        /// <value>The error description, if supplied.</value>
        [JsonRequired]
        [ProtoMember(1, Name = nameof(ErrorMessage))]
        public string? ErrorMessage { get; init; }

        /// <summary>
        /// Gets the members involved in the validation error.
        /// </summary>
        /// <value>The affected member names, or an empty array for an object-level failure.</value>
        [JsonRequired]
        [ProtoMember(2, Name = nameof(MemberNames))]
        public ImmutableArray<string> MemberNames { get; init; } = [];

        public static implicit operator Failure(ValidationResult failure)
        {
            _ = failure.MustNotBeNull(message: ImplicitFailureRequired);

            return new Failure
            {
                ErrorMessage = failure.ErrorMessage,
                MemberNames = [.. failure.MemberNames],
            };
        }

        public static implicit operator ValidationResult(Failure failure)
        {
            _ = failure.MustNotBeNull(message: ImplicitFailureRequired);

            return new ValidationResult(failure.ErrorMessage, failure.MemberNames);
        }
    }
}