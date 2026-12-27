namespace Mu;

using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Light.GuardClauses;
using ProtoBuf;
using static Mu.Contract_Resources;

/// <summary>
/// Defines the serialization contracts for results and validation failures.
/// </summary>
public static partial class Result
{
    /// <summary>
    /// Represents a result in the protobuf model.
    /// </summary>
    /// <typeparam name="T">The value type carried by a successful result.</typeparam>
    [ProtoContract]
    internal sealed record Contract<T>
        where T : notnull
    {
        /// <summary>
        /// Gets a value indicating whether the operation succeeded.
        /// </summary>
        /// <value><see langword="true"/> when the contract carries a successful value.</value>
        [JsonRequired]
        [ProtoMember(1, Name = nameof(IsSuccessful))]
        public bool IsSuccessful { get; init; }

        /// <summary>
        /// Gets the serialized validation failures.
        /// </summary>
        /// <value>The errors to reconstruct when the operation failed.</value>
        [JsonRequired]
        [ProtoMember(2, Name = nameof(Failures))]
        public ImmutableArray<Failure> Failures { get; init; } = [];

        /// <summary>
        /// Gets the value returned by the operation.
        /// </summary>
        /// <value>The successful payload, or the default value for a failure.</value>
        [JsonRequired]
        [ProtoMember(3, Name = nameof(Value))]
        public T? Value { get; init; }

        public static implicit operator Contract<T>(Result<T>? result)
        {
            if (result is null)
            {
                return new Contract<T>();
            }

            return result.IsSuccessful
                ? new Contract<T> { IsSuccessful = true, Value = result.Value }
                : new Contract<T> { Failures = [.. result.Failures.Select(static failure => (Failure)failure)] };
        }

        public static implicit operator Result<T>(Contract<T> contract)
        {
            _ = contract.MustNotBeNull(message: ImplicitContractRequired);

            if (contract.IsSuccessful)
            {
                return contract.Value!;
            }

            ImmutableArray<ValidationResult> failures = [.. contract.Failures.Select(static failure => (ValidationResult)failure)];

            return failures;
        }
    }
}