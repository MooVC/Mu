namespace Mu.Communications.Messaging;

using System.Text.Json.Serialization;
using Ardalis.GuardClauses;
using Mu.Communications.Tracing;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using ProtoBuf;
using static Mu.Communications.Messaging.Event_Resources;

/// <summary>
/// Represents a concrete event containing a fact and its aggregate origin.
/// </summary>
/// <typeparam name="TFact">The emitted fact type.</typeparam>
/// <typeparam name="TIdentity">The aggregate identity type.</typeparam>
[ProtoContract(SkipConstructor = true)]
public sealed record Event<TFact, TIdentity>
    : Event
    where TFact : Fact
    where TIdentity : struct
{
    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Event{TFact, TIdentity}"/> record.
    /// </summary>
    /// <param name="committedAt">The commit timestamp shared by the batch.</param>
    /// <param name="context">The causation and correlation identifiers for this message.</param>
    /// <param name="fact">The committed domain fact.</param>
    /// <param name="origin">The aggregate identity and stream revision of this fact.</param>
    /// <param name="preparedAt">The original preparation timestamp.</param>
    [JsonConstructor]
    internal Event(DateTimeOffset committedAt, Ledger context, TFact fact, Reference<TIdentity> origin, DateTimeOffset preparedAt)
        : base()
    {
        _ = Guard.Against.Null(fact, message: FactRequired);

        CommittedAt = committedAt;
        Fact = fact;
        Ledger = context;
        Origin = origin;
        PreparedAt = preparedAt;
    }

    /// <inheritdoc/>
    [ProtoMember(3, Name = nameof(CommittedAt))]
    public override DateTimeOffset CommittedAt { get; }

    /// <summary>
    /// Gets the strongly-typed fact carried by the event.
    /// </summary>
    /// <value>The committed instance of <typeparamref name="TFact"/>.</value>
    [ProtoMember(4, Name = nameof(Fact))]
    public override TFact Fact { get; }

    /// <inheritdoc/>
    [ProtoMember(1, Name = nameof(Ledger))]
    public override Ledger Ledger { get; }

    /// <summary>
    /// Gets the aggregate reference from which the fact originated.
    /// </summary>
    /// <value>The aggregate identity and the revision at which the fact was committed.</value>
    [ProtoMember(5, Name = nameof(Origin))]
    public Reference<TIdentity> Origin { get; }

    /// <inheritdoc/>
    [ProtoMember(2, Name = nameof(PreparedAt))]
    public override DateTimeOffset PreparedAt { get; }

    /// <inheritdoc />
    [ProtoIgnore]
    internal override Revision Revision => new(CommittedAt, Origin.Revision);
}