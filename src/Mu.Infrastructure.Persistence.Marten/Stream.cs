namespace Mu.Infrastructure.Persistence.Marten;

using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using global::Marten;
using global::Marten.Services;
using JasperFx.Events;
using MooVC;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using Mu.Persistence;
using Npgsql;
using static Light.GuardClauses.Check;
using static Mu.Infrastructure.Persistence.Marten.Stream_Resources;
using DomainFact = Mu.Modelling.Behavior.Fact;
using Event = Mu.Communications.Messaging.Event;

/// <summary>
/// Persists aggregate facts in PostgreSQL through Marten.
/// </summary>
/// <typeparam name="TAggregate">The aggregate whose facts the stream stores.</typeparam>
/// <typeparam name="TIdentity">The type of the aggregate identity.</typeparam>
/// <remarks>
/// The stream is thread-safe. Each idempotent execution shares a transaction with its own sequential reads and writes.
/// Other operations open independent Marten sessions.
/// </remarks>
public sealed partial class Stream<TAggregate, TIdentity> : IStream<TIdentity>, IIdempotencyStore
    where TAggregate : Aggregate
    where TIdentity : struct
{
    private readonly FrozenDictionary<Type, string> _aliases;
    private readonly FrozenDictionary<string, Type> _facts;
    private readonly Keys<TIdentity> _keys;
    private readonly JsonSerializerOptions _serializer;
    private readonly IDocumentStore _store;
    private readonly AsyncLocal<NpgsqlTransaction?> _transaction = new();

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="Stream{TAggregate, TIdentity}"/> class.
    /// </summary>
    /// <param name="store">The caller-owned Marten document store configured for string stream keys.</param>
    /// <param name="category">A stable stream category unique to this aggregate type.</param>
    /// <param name="facts">A mapping from stable aliases to the concrete fact types this aggregate can replay.</param>
    /// <param name="conversion">An optional JSON converter that encodes equal identities as identical stream keys.</param>
    /// <param name="serialization">Optional JSON settings for fact payloads. These settings do not affect stream keys.</param>
    /// <exception cref="ArgumentNullException">The store, category or fact mapping is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// The store uses GUID stream keys, the category is blank, or the mapping is empty or invalid.
    /// Each concrete fact type for this aggregate must have exactly one nonblank alias.
    /// </exception>
    public Stream(
        IDocumentStore store,
        string category,
        IReadOnlyDictionary<string, Type> facts,
        JsonConverter<TIdentity>? conversion = default,
        JsonSerializerOptions? serialization = default)
    {
        _store = store.MustNotBeNull(message: ConstructorStoreRequired);
        _keys = new Keys<TIdentity>(category, conversion);
        _ = facts.MustNotBeNull(message: ConstructorFactTypesRequired);

        if (_store.Options.Events.StreamIdentity != StreamIdentity.AsString)
        {
            throw new ArgumentException(ConstructorStringKeysRequired, nameof(store));
        }

        if (facts.Count == 0
            || facts.Any(pair => string.IsNullOrWhiteSpace(pair.Key)
                || !typeof(Fact<TAggregate>).IsAssignableFrom(pair.Value)
                || pair.Value.IsAbstract
                || pair.Value.ContainsGenericParameters)
            || facts.Values.Distinct().Count() != facts.Count)
        {
            throw new ArgumentException(ConstructorFactTypesInvalid, nameof(facts));
        }

        _aliases = facts.ToFrozenDictionary(pair => pair.Value, pair => pair.Key);
        _facts = facts.ToFrozenDictionary(StringComparer.Ordinal);
        _serializer = serialization is null ? JsonSerializerOptions.Default : new JsonSerializerOptions(serialization);
    }

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">The expected revision is zero.</exception>
    /// <exception cref="StreamConcurrencyException">The stream is missing or its revision has changed.</exception>
    public Task<DateTimeOffset> Append(IEnumerable<DomainFact> facts, TIdentity identity, Revision revision, CancellationToken cancellationToken)
    {
        _ = facts.MustNotBeNull(message: WriteFactsRequired);
        _ = revision.Number.MustBePositive(static revision => new ArgumentOutOfRangeException(nameof(revision), revision, AppendRevisionRequired));

        return Write(facts, identity, revision.Number, cancellationToken);
    }

    /// <inheritdoc />
    /// <exception cref="InvalidDataException">
    /// A stored event has an unknown alias, an invalid format or inconsistent fact metadata.
    /// </exception>
    public async Task<ImmutableArray<Event>> Find(IStream<TIdentity>.FindOptions options, CancellationToken cancellationToken)
    {
        _ = options.MustNotBeNull(message: FindOptionsRequired);

        cancellationToken.ThrowIfCancellationRequested();

        if (options.Revision.From > long.MaxValue)
        {
            return [];
        }

        await using IQuerySession session = _transaction.Value is { } transaction
            ? _store.QuerySession(SessionOptions.ForTransaction(transaction, shouldAutoCommit: false))
            : _store.QuerySession();

        IQueryable<IEvent> query = session.Events.QueryAllRawEvents();

        bool all = EqualityComparer<TIdentity>.Default.Equals(options.Identity, default);

        if (all)
        {
            string prefix = _keys.Prefix;
            query = query.Where(item => item.StreamKey!.StartsWith(prefix, StringComparison.Ordinal));
        }
        else
        {
            string key = _keys.Encode(options.Identity);
            query = query.Where(item => item.StreamKey == key);
        }

        if (options.Revision != default)
        {
            long from = (long)options.Revision.From;
            long to = (long)Math.Min(options.Revision.To, long.MaxValue);
            query = query.Where(item => item.Version >= from && item.Version <= to);
        }

        IReadOnlyList<IEvent> rows = await query
            .OrderBy(item => item.StreamKey)
            .ThenBy(item => item.Version)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return Read(rows, options, cancellationToken);
    }

    /// <inheritdoc />
    /// <exception cref="StreamConcurrencyException">A stream already exists for this identity in the category.</exception>
    public Task<DateTimeOffset> Initiate(IEnumerable<DomainFact> facts, TIdentity identity, CancellationToken cancellationToken)
    {
        _ = facts.MustNotBeNull(message: WriteFactsRequired);

        return Write(facts, identity, 0, cancellationToken);
    }

    /// <summary>
    /// Reconstructs domain events from the ordered rows returned by the stream query.
    /// </summary>
    /// <param name="rows">The stored events in stream and revision order.</param>
    /// <param name="options">The query filters and requested stream identity.</param>
    /// <param name="cancellationToken">A token that can cancel replay between events.</param>
    /// <returns>The matching events with their original identities and revisions.</returns>
    internal ImmutableArray<Event> Read(IReadOnlyList<IEvent> rows, IStream<TIdentity>.FindOptions options, CancellationToken cancellationToken)
    {
        _ = rows.MustNotBeNull(message: ReadRowsRequired);
        _ = options.MustNotBeNull(message: FindOptionsRequired);

        bool all = EqualityComparer<TIdentity>.Default.Equals(options.Identity, default);
        var matches = ImmutableArray.CreateBuilder<Event>(rows.Count);

        foreach (IEvent item in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (item.Data is not Fact stored || item.StreamKey is null)
            {
                throw new InvalidDataException(FindInvalidEvent.Format(item.Version));
            }

            if (!_facts.TryGetValue(stored.Alias, out Type? type))
            {
                throw new InvalidDataException(FindUnknownFact.Format(stored.Alias));
            }

            if ((!options.Facts.IsDefaultOrEmpty && !options.Facts.Contains(type)) || !Includes(options.Committed, stored.CommittedAt))
            {
                continue;
            }

            if (stored.Data.Deserialize(type, _serializer) is not DomainFact fact
                || fact.Identity != stored.Identity
                || fact.Proposed != stored.Proposed)
            {
                throw new InvalidDataException(FindInvalidEvent.Format(item.Version));
            }

            if (Includes(options.Proposed, fact.Proposed))
            {
                TIdentity identity = all ? _keys.Decode(item.StreamKey) : options.Identity;
                var origin = new Reference<TIdentity>(identity, checked((ulong)item.Version));

                matches.Add(Event.FromFact(stored.CommittedAt, fact, origin));
            }
        }

        return matches.ToImmutable();
    }

    private static bool Includes(Range<DateTimeOffset> range, DateTimeOffset value)
    {
        return range == default || (value >= range.From && value <= range.To);
    }

    private Fact Encode(DomainFact fact, DateTimeOffset committedAt)
    {
        _ = fact.MustNotBeNull(message: WriteFactRequired);

        Type type = fact.GetType();

        if (!_aliases.TryGetValue(type, out string? alias))
        {
            throw new ArgumentException(WriteFactTypeUnregistered.Format(type), nameof(fact));
        }

        JsonElement data = JsonSerializer.SerializeToElement(fact, type, _serializer);

        // A parameterless fact constructor can silently replace the original causal metadata.
        if (data.Deserialize(type, _serializer) is not DomainFact replay || replay.Identity != fact.Identity || replay.Proposed != fact.Proposed)
        {
            throw new JsonException(WriteFactNotSerializable.Format(alias));
        }

        return new Fact(alias, committedAt, fact.Identity, fact.Proposed, data);
    }

    private async Task<DateTimeOffset> Write(IEnumerable<DomainFact> facts, TIdentity identity, ulong expected, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string key = _keys.Encode(identity);
        DateTimeOffset committedAt = DateTimeOffset.UtcNow;
        object[] batch = [.. facts.Select(fact => Encode(fact, committedAt))];

        if (batch.Length == 0)
        {
            if (expected == 0)
            {
                throw new ArgumentException(InitiateFactsRequired, nameof(facts));
            }

            return committedAt;
        }

        await using IDocumentSession session = _transaction.Value is { } transaction
            ? _store.LightweightSession(SessionOptions.ForTransaction(transaction, shouldAutoCommit: false))
            : _store.LightweightSession();

        try
        {
            if (expected == 0)
            {
                _ = session.Events.StartStream(key, batch);
            }
            else
            {
                // Marten checks the final stream version, whereas Mu supplies the version before the write.
                long finalVersion = checked((long)expected + batch.Length);
                _ = session.Events.Append(key, finalVersion, batch);
            }

            await session.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            return committedAt;
        }
        catch (Exception exception) when (exception is EventStreamUnexpectedMaxEventIdException or ExistingStreamIdCollisionException)
        {
            throw new StreamConcurrencyException(WriteConcurrencyConflict.Format(identity, expected), exception);
        }
    }
}