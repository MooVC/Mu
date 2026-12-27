namespace Mu.Communications.Messaging;

using System.Text.Json.Serialization;
using Light.GuardClauses;
using Mu.Communications.Tracing;
using ProtoBuf;
using static Mu.Communications.Messaging.Outcome_Resources;

/// <summary>
/// Wraps a use case result as a synchronous outcome message.
/// </summary>
/// <typeparam name="TResult">The successful result type.</typeparam>
[ProtoContract(SkipConstructor = true)]
public sealed record Outcome<TResult>
    : Message
    where TResult : notnull
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Outcome{TResult}"/> record.
    /// </summary>
    /// <param name="ledger">The causation and correlation identifiers for this message.</param>
    /// <param name="result">The successful value or the validation failures returned by the use case.</param>
    internal Outcome(Ledger ledger, Result<TResult> result)
        : this(ledger, DateTimeOffset.UtcNow, result)
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Outcome{TResult}"/> record.
    /// </summary>
    /// <param name="ledger">The causation and correlation identifiers for this message.</param>
    /// <param name="preparedAt">The original preparation timestamp.</param>
    /// <param name="result">The successful value or the validation failures returned by the use case.</param>
    [JsonConstructor]
    internal Outcome(Ledger ledger, DateTimeOffset preparedAt, Result<TResult> result)
        : base()
    {
        Ledger = ledger;
        PreparedAt = preparedAt;
        Result = result.MustNotBeNull(message: ConstructorResultRequired);
    }

    /// <inheritdoc/>
    [ProtoMember(1, Name = nameof(Ledger))]
    public override Ledger Ledger { get; }

    /// <inheritdoc/>
    [ProtoMember(2, Name = nameof(PreparedAt))]
    public override DateTimeOffset PreparedAt { get; }

    /// <summary>
    /// Gets the result carried by the outcome.
    /// </summary>
    /// <value>The successful value or the validation failures returned by the use case.</value>
    [ProtoMember(3, Name = nameof(Result))]
    public Result<TResult> Result { get; }

    /// <summary>
    /// Converts an outcome to its wrapped result.
    /// </summary>
    /// <param name="response">The outcome to unwrap.</param>
    /// <returns>The enclosed result.</returns>
    public static implicit operator Result<TResult>(Outcome<TResult> response)
    {
        _ = response.MustNotBeNull(message: ImplicitResponseRequired);

        return response.Result;
    }
}