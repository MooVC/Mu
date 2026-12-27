namespace Mu;

using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using Ardalis.GuardClauses;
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
        [ProtoMember(1, Name = nameof(ErrorMessage))]
        public string? ErrorMessage { get; init; }

        /// <summary>
        /// Gets the members involved in the validation error.
        /// </summary>
        /// <value>The affected member names, or an empty array for an object-level failure.</value>
        [ProtoMember(2, Name = nameof(MemberNames))]
        public ImmutableArray<string> MemberNames { get; init; } = [];

        public static implicit operator Failure(ValidationResult failure)
        {
            _ = Guard.Against.Null(failure, message: ImplicitFailureRequired);

            return new Failure
            {
                ErrorMessage = failure.ErrorMessage,
                MemberNames = [.. failure.MemberNames],
            };
        }

        public static implicit operator ValidationResult(Failure failure)
        {
            _ = Guard.Against.Null(failure, message: ImplicitFailureRequired);

            return new ValidationResult(failure.ErrorMessage, failure.MemberNames);
        }
    }
}