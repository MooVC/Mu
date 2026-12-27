namespace Mu.Persistence;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using Ardalis.GuardClauses;
using MooVC;
using Mu.Communications.Messaging;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using Mu.Persistence.Configuration;
using static Mu.Persistence.InMemoryStream_Resources;

/// <summary>
/// Stores aggregate events in memory for development and testing scenarios.
/// </summary>
/// <typeparam name="TIdentity">The type of the aggregate identifier.</typeparam>
public sealed class InMemoryStream<TIdentity>
    : IStream<TIdentity>
    where TIdentity : struct
{
    /// <summary>
    /// The configuration value that selects in-memory event storage.
    /// </summary>
    public static readonly WriteStoreType InMemory = new(nameof(InMemory));

    private readonly List<StoredEvent> _events = [];
    private readonly Dictionary<TIdentity, ulong> _revisions = [];
    private readonly SemaphoreSlim _semaphore;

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
    internal InMemoryStream(SemaphoreSlim semaphore)
    {
        _semaphore = Guard.Against.Null(semaphore, message: SemaphoreRequired);
    }

    /// <inheritdoc />
    public async Task<DateTimeOffset> Append(IEnumerable<Fact> facts, TIdentity identity, Revision revision, CancellationToken cancellationToken)
    {
        _ = Guard.Against.Null(facts, message: AppendFactsRequired.Format(identity, revision.Number));
        _ = Guard.Against.Default(identity, message: AppendIdentityRequired);

        ImmutableArray<Fact> buffered = [.. facts];

        if (buffered.Length == 0)
        {
            return DateTimeOffset.UtcNow;
        }

        await _semaphore
            .WaitAsync(cancellationToken)
            .ConfigureAwait(false);

        try
        {
            if (!_revisions.TryGetValue(identity, out ulong current))
            {
                throw new InvalidOperationException(AppendIdentityInitiatedRequired.Format(identity));
            }

            if (current != revision.Number)
            {
                throw new StreamConcurrencyException(
                    AppendRevisionMatchRequired.Format(identity, current, revision.Number));
            }

            return Write(buffered, identity, current);
        }
        finally
        {
            _ = _semaphore.Release();
        }
    }

    /// <inheritdoc />
    public async Task<ImmutableArray<Event>> Find(IStream<TIdentity>.FindOptions options, CancellationToken cancellationToken)
    {
        _ = Guard.Against.Null(options, message: FindOptionsRequired);

        await _semaphore
            .WaitAsync(cancellationToken)
            .ConfigureAwait(false);

        try
        {
            IEnumerable<StoredEvent> matches = _events;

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
        _ = Guard.Against.Null(facts, message: InitiateFactsRequired.Format(identity));
        _ = Guard.Against.Default(identity, message: InitiateIdentityRequired.Format(identity));

        ImmutableArray<Fact> buffered = [.. facts];

        await _semaphore
            .WaitAsync(cancellationToken)
            .ConfigureAwait(false);

        try
        {
            if (_revisions.ContainsKey(identity))
            {
                throw new StreamConcurrencyException(InitiateIdentityUninitiatedRequired.Format(identity));
            }

            return Write(buffered, identity, 0);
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

    private DateTimeOffset Write(ImmutableArray<Fact> facts, TIdentity identity, ulong revision)
    {
        DateTimeOffset committedAt = DateTimeOffset.UtcNow;
        var events = new List<StoredEvent>(facts.Length);

        for (int index = 0; index < facts.Length; index++)
        {
            Fact fact = facts[index];

            _ = Guard.Against.Null(fact, message: WriteFactRequired.Format(index, identity, revision));

            revision = checked(revision + 1);

            var origin = new Reference<TIdentity>(identity, revision);
            var @event = Event.FromFact(committedAt, fact, origin);

            events.Add(new StoredEvent(@event, identity, revision));
        }

        _events.AddRange(events);
        _revisions[identity] = revision;

        return committedAt;
    }

    private sealed record StoredEvent(Event Event, TIdentity Identity, ulong Revision);
}