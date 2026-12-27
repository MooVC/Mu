namespace Mu.Communications.Messaging;

using System;
using System.Text.Json.Serialization;
using Light.GuardClauses;
using Mu.Communications.Tracing;
using Mu.Modelling.Behavior;
using ProtoBuf;
using static Mu.Communications.Messaging.Intent_Resources;

/// <summary>
/// Wraps a use case as a synchronous intent message.
/// </summary>
/// <typeparam name="TUseCase">The use case type being expressed.</typeparam>
[ProtoContract(SkipConstructor = true)]
public sealed record Intent<TUseCase>
    : Message
    where TUseCase : UseCase
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Intent{TUseCase}"/> record.
    /// </summary>
    /// <param name="ledger">The causation and correlation identifiers for this message.</param>
    /// <param name="useCase">The use case to execute.</param>
    internal Intent(Ledger ledger, TUseCase useCase)
        : this(ledger, DateTimeOffset.UtcNow, useCase)
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Intent{TUseCase}"/> record.
    /// </summary>
    /// <param name="ledger">The causation and correlation identifiers for this message.</param>
    /// <param name="preparedAt">The original preparation timestamp.</param>
    /// <param name="useCase">The use case to execute.</param>
    [JsonConstructor]
    internal Intent(Ledger ledger, DateTimeOffset preparedAt, TUseCase useCase)
        : base()
    {
        _ = useCase.MustNotBeNull(message: UseCaseRequired);

        Ledger = ledger;
        PreparedAt = preparedAt;
        UseCase = useCase;
    }

    /// <inheritdoc/>
    [ProtoMember(1, Name = nameof(Ledger))]
    public override Ledger Ledger { get; }

    /// <inheritdoc/>
    [ProtoMember(2, Name = nameof(PreparedAt))]
    public override DateTimeOffset PreparedAt { get; }

    /// <summary>
    /// Gets the use case carried by the intent.
    /// </summary>
    /// <value>The request to execute.</value>
    [ProtoMember(3, Name = nameof(UseCase))]
    public TUseCase UseCase { get; }

    /// <summary>
    /// Converts an intent to its wrapped use case.
    /// </summary>
    /// <param name="request">The intent to unwrap.</param>
    /// <returns>The enclosed use case.</returns>
    public static implicit operator TUseCase(Intent<TUseCase> request)
    {
        _ = request.MustNotBeNull(message: ImplicitRequestRequired);

        return request.UseCase;
    }

    /// <summary>
    /// Creates an outcome message from a use case execution result.
    /// </summary>
    /// <typeparam name="TResult">The type of the successful result.</typeparam>
    /// <param name="result">The successful value or the validation failures returned by the use case.</param>
    /// <returns>An outcome linked to this use case by its causation identifier.</returns>
    public Outcome<TResult> Yields<TResult>(Result<TResult> result)
        where TResult : notnull
    {
        _ = result.MustNotBeNull(message: YieldsResultRequired);

        Ledger ledger = Ledger.Next(UseCase.Identity);

        return new(ledger, result);
    }
}