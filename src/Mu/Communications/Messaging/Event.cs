namespace Mu.Communications.Messaging;

using System.Collections.Concurrent;
using System.Collections.Immutable;
using Light.GuardClauses;
using Mu.Communications.Tracing;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using static Mu.Communications.Messaging.Event_Resources;

/// <summary>
/// Base type for asynchronous event messages that carry facts.
/// </summary>
public abstract record Event
    : Message
{
    private static readonly ConcurrentDictionary<(Type Fact, Type Identity), Delegate> _factories = new();

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Event"/> record.
    /// </summary>
    private protected Event()
    {
    }

    private delegate Event Factory<TIdentity>(DateTimeOffset committedAt, Fact fact, Reference<TIdentity> origin)
        where TIdentity : struct;

    /// <summary>
    /// Gets the time the fact was committed to persistence.
    /// </summary>
    /// <value>The timestamp shared by all facts committed in the same batch.</value>
    public abstract DateTimeOffset CommittedAt { get; }

    /// <summary>
    /// Gets the fact carried by the event.
    /// </summary>
    /// <value>The domain fact recorded at this stream revision.</value>
    public abstract Fact Fact { get; }

    /// <summary>
    /// Gets the committed stream revision supplied by the event's origin.
    /// </summary>
    /// <value>The commit timestamp and revision number for this event.</value>
    internal abstract Revision Revision { get; }

    /// <summary>
    /// Reconstructs a committed event using the concrete type of a stored fact.
    /// </summary>
    /// <typeparam name="TIdentity">The type of the aggregate identity.</typeparam>
    /// <param name="committedAt">The original commit timestamp shared by the batch.</param>
    /// <param name="fact">The original fact, including its identity and proposal timestamp.</param>
    /// <param name="origin">The aggregate identity and stream revision of this fact.</param>
    /// <returns>An event that preserves the concrete fact type and its stream position.</returns>
    public static Event FromFact<TIdentity>(DateTimeOffset committedAt, Fact fact, Reference<TIdentity> origin)
        where TIdentity : struct
    {
        _ = fact.MustNotBeNull(message: FactRequired);

        // Bind once per type pair, including non-public fact types in consumer assemblies.
        var factory = (Factory<TIdentity>)_factories.GetOrAdd((fact.GetType(), typeof(TIdentity)), static types =>
        {
            Factory<TIdentity> template = Create<Fact, TIdentity>;

            return template.Method
                .GetGenericMethodDefinition()
                .MakeGenericMethod(types.Fact, types.Identity)
                .CreateDelegate<Factory<TIdentity>>();
        });

        return factory(committedAt, fact, origin);
    }

    /// <summary>
    /// Builds the ordered event batch to publish in the same transaction as the stream write.
    /// </summary>
    /// <typeparam name="TIdentity">The type of the aggregate identity.</typeparam>
    /// <param name="committedAt">The commit timestamp shared by the batch.</param>
    /// <param name="facts">The proposed facts, in order.</param>
    /// <param name="identity">The identity of the aggregate that proposed the facts.</param>
    /// <param name="revision">The stream revision before this batch, or zero for a new stream.</param>
    /// <returns>One typed event per fact with consecutive origin revisions.</returns>
    public static ImmutableArray<Event> FromFacts<TIdentity>(DateTimeOffset committedAt, IEnumerable<Fact> facts, TIdentity identity, ulong revision)
        where TIdentity : struct
    {
        _ = facts.MustNotBeNull(message: FromFactsBatchRequired);
        _ = identity.MustNotBeDefault(message: FromFactsIdentityRequired);

        ImmutableArray<Event>.Builder events = ImmutableArray.CreateBuilder<Event>();

        foreach (Fact fact in facts)
        {
            revision = checked(revision + 1);

            events.Add(FromFact(committedAt, fact, new Reference<TIdentity>(identity, revision)));
        }

        return events.DrainToImmutable();
    }

    private static Event<TFact, TIdentity> Create<TFact, TIdentity>(DateTimeOffset committedAt, Fact fact, Reference<TIdentity> origin)
        where TFact : Fact
        where TIdentity : struct
    {
        var ledger = new Ledger(fact.Identity);

        return new Event<TFact, TIdentity>(committedAt, ledger, (TFact)fact, origin, committedAt);
    }
}