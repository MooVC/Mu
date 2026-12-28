namespace Mu.Auditing;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Light.GuardClauses;
using MooVC;
using Mu.Communications.Messaging;
using static Mu.Auditing.InMemoryAuditor_Resources;

/// <summary>
/// Stores message audits in memory for development and testing scenarios.
/// </summary>
public sealed partial class InMemoryAuditor
    : IAuditor
{
    private readonly Dictionary<Guid, Entry> _entries = [];
    private readonly Lock _synchronization = new();

    /// <summary>
    /// Gets an immutable snapshot of the captured audit entries.
    /// </summary>
    /// <value>The entries as they were when the snapshot was taken. Later changes are visible in a new snapshot.</value>
    public ImmutableArray<Entry> Entries
    {
        get
        {
            lock (_synchronization)
            {
                if (field.IsDefault)
                {
                    field = [.. _entries.Values];
                }

                return field;
            }
        }

        private set;
    }

    /// <inheritdoc/>
    public Task<Guid> Capture(Message message, CancellationToken cancellationToken)
    {
        _ = message.MustNotBeNull(message: CaptureMessageRequired);

        lock (_synchronization)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var identity = Guid.CreateVersion7();

            _entries.Add(identity, new Entry(identity, message));
            Entries = default;

            return Task.FromResult(identity);
        }
    }

    /// <inheritdoc/>
    public Task Complete<TResult>(Guid identity, Outcome<TResult> outcome, CancellationToken cancellationToken)
        where TResult : notnull
    {
        _ = outcome.MustNotBeNull(message: CompleteOutcomeRequired);
        _ = identity.MustNotBeDefault(message: UpdateIdentityRequired);

        lock (_synchronization)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Entry entry = GetPendingEntry(identity);

            _entries[identity] = entry with { Outcome = outcome };
            Entries = default;
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task Fail(Exception cause, Guid identity, CancellationToken cancellationToken)
    {
        _ = cause.MustNotBeNull(message: FailCauseRequired);
        _ = identity.MustNotBeDefault(message: UpdateIdentityRequired);

        lock (_synchronization)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Entry entry = GetPendingEntry(identity);

            _entries[identity] = entry with { Cause = cause };
            Entries = default;
        }

        return Task.CompletedTask;
    }

    private Entry GetPendingEntry(Guid identity)
    {
        if (!_entries.TryGetValue(identity, out Entry? entry))
        {
            throw new InvalidOperationException(UpdateIdentityCapturedRequired.Format(identity));
        }

        if (entry.Outcome is not null || entry.Cause is not null)
        {
            throw new InvalidOperationException(UpdateIdentityPendingRequired.Format(identity));
        }

        return entry;
    }
}