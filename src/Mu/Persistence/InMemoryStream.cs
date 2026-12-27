namespace Mu.Persistence;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using MooVC;
using Mu.Communications.Messaging;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using Mu.Persistence.Configuration;
using static Light.GuardClauses.Check;
using static Mu.Persistence.InMemoryStream_Resources;

/// <summary>
/// Stores aggregate events in memory for development and testing scenarios.
/// </summary>
/// <typeparam name="TIdentity">The type of the aggregate identifier.</typeparam>
public sealed partial class InMemoryStream<TIdentity>
    : IStream<TIdentity>, IIdempotencyStore
    where TIdentity : struct
{
    /// <summary>
    /// The configuration value that selects in-memory event storage.
    /// </summary>
    public static readonly WriteStoreType InMemory = new(nameof(InMemory));

    private readonly List<StoredEvent> _events = [];
    private readonly SemaphoreSlim _semaphore;
    private readonly TimeProvider _timeProvider;
    private ImmutableDictionary<TIdentity, ulong> _revisions = ImmutableDictionary<TIdentity, ulong>.Empty;

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="InMemoryStream{TIdentity}"/> class.
    /// </summary>
    public InMemoryStream()
        : this(new SemaphoreSlim(1, 1))
    {
    }

    /// <summary>
    /// Initializes a <see langword="new"/> instance of the <see cref="InMemoryStream{TIdentity}"/> class.
    /// </summary>
    /// <param name="semaphore">The semaphore used to synchronize access to the stream.</param>
    /// <param name="timeProvider">The clock used for commit timestamps and idempotency retention.</param>
    internal InMemoryStream(SemaphoreSlim semaphore, TimeProvider? timeProvider = default)
    {
        _semaphore = semaphore.MustNotBeNull(message: SemaphoreRequired);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public async Task<DateTimeOffset> Append(IEnumerable<Fact> facts, TIdentity identity, Revision revision, CancellationToken cancellationToken)
    {
        _ = facts.MustNotBeNull(message: AppendFactsRequired.Format(identity, revision.Number));
        _ = identity.MustNotBeDefault(message: AppendIdentityRequired);
        _ = revision.Number.MustBePositive(static revision => new ArgumentOutOfRangeException(nameof(revision), revision, AppendRevisionRequired));

        cancellationToken.ThrowIfCancellationRequested();

        ImmutableArray<Fact> buffered = [.. facts];

        if (buffered.Length == 0)
        {
            return _timeProvider.GetUtcNow();
        }

        await _semaphore
            .WaitAsync(cancellationToken)
            .ConfigureAwait(false);

        try
        {
            Transaction? transaction = Current;

            if (!(transaction?.Revisions ?? _revisions).TryGetValue(identity, out ulong current))
            {
                throw new InvalidOperationException(AppendIdentityInitiatedRequired.Format(identity));
            }

            if (current != revision.Number)
            {
                throw new StreamConcurrencyException(
                    AppendRevisionMatchRequired.Format(identity, current, revision.Number));
            }

            return Write(buffered, identity, current, transaction);
        }
        finally
        {
            _ = _semaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task<ImmutableArray<Event>> Find(IStream<TIdentity>.FindOptions options, CancellationToken cancellationToken)
    {
        _ = options.MustNotBeNull(message: FindOptionsRequired);

        await _semaphore
            .WaitAsync(cancellationToken)
            .ConfigureAwait(false);

        try
        {
            Transaction? transaction = Current;
            IEnumerable<StoredEvent> matches = transaction is null
                ? _events
                : _events.Take(transaction.Offset).Concat(transaction.Events);

            if (!options.Facts.IsDefaultOrEmpty)
            {
                matches = matches.Where(stored => options.Facts.Contains(stored.Event.Fact.GetType()));
            }

            if (options.Committed != default)
            {
                matches = matches.Where(stored => IsWithin(stored.Event.CommittedAt, options.Committed));
            }

            if (options.Proposed != default)
            {
                matches = matches.Where(stored => IsWithin(stored.Event.Fact.Proposed, options.Proposed));
            }

            if (options.Revision != default)
            {
                matches = matches.Where(stored => IsWithin(stored.Revision, options.Revision));
            }

            if (!EqualityComparer<TIdentity>.Default.Equals(options.Identity, default))
            {
                matches = matches.Where(stored => EqualityComparer<TIdentity>.Default.Equals(stored.Identity, options.Identity));
            }

            return [.. matches.Select(stored => stored.Event)];
        }
        finally
        {
            _ = _semaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task<DateTimeOffset> Initiate(IEnumerable<Fact> facts, TIdentity identity, CancellationToken cancellationToken)
    {
        _ = facts.MustNotBeNull(message: InitiateFactsRequired.Format(identity));
        _ = identity.MustNotBeDefault(message: InitiateIdentityRequired.Format(identity));

        cancellationToken.ThrowIfCancellationRequested();

        ImmutableArray<Fact> buffered = [.. facts];
        InvalidArgument(buffered.IsEmpty, nameof(facts), InitiateFactsRequired.Format(identity));

        await _semaphore
            .WaitAsync(cancellationToken)
            .ConfigureAwait(false);

        try
        {
            Transaction? transaction = Current;

            if ((transaction?.Revisions ?? _revisions).ContainsKey(identity))
            {
                throw new StreamConcurrencyException(InitiateIdentityUninitiatedRequired.Format(identity));
            }

            return Write(buffered, identity, 0, transaction);
        }
        finally
        {
            _ = _semaphore.Release();
        }
    }

    private static bool IsWithin<T>(T value, Range<T> range)
        where T : IComparable<T>
    {
        return value.CompareTo(range.From) >= 0 && value.CompareTo(range.To) <= 0;
    }

    private DateTimeOffset Write(ImmutableArray<Fact> facts, TIdentity identity, ulong revision, Transaction? transaction)
    {
        DateTimeOffset committedAt = _timeProvider.GetUtcNow();
        var events = new List<StoredEvent>(facts.Length);

        for (int index = 0; index < facts.Length; index++)
        {
            Fact fact = facts[index];

            _ = fact.MustNotBeNull(message: WriteFactRequired.Format(index, identity, revision));

            revision = checked(revision + 1);

            var origin = new Reference<TIdentity>(identity, revision);
            var @event = Event.FromFact(committedAt, fact, origin);

            events.Add(new StoredEvent(@event, identity, revision));
        }

        if (transaction is null)
        {
            _revisions = _revisions.SetItem(identity, revision);
            _events.AddRange(events);
        }
        else
        {
            transaction.Revisions = transaction.Revisions.SetItem(identity, revision);
            transaction.Events.AddRange(events);
        }

        return committedAt;
    }

    private sealed record StoredEvent(Event Event, TIdentity Identity, ulong Revision);
}