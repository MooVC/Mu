namespace Mu.Persistence;

using System.Collections.Immutable;

public sealed partial class InMemoryStream<TIdentity>
{
    private sealed class Transaction(int offset, ImmutableDictionary<TIdentity, ulong> revisions, ImmutableList<StoredEvent>? events = null)
    {
        internal ImmutableList<StoredEvent> Events { get; set; } = events ?? [];

        internal int InitialCount { get; } = events?.Count ?? 0;

        internal int Offset { get; } = offset;

        internal ImmutableDictionary<TIdentity, ulong> Revisions { get; set; } = revisions;
    }
}