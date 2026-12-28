namespace Mu.Persistence;

using System.Collections.Immutable;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;

public sealed partial class InMemoryStream<TIdentity>
{
    // Only the stream writer can publish, while holding the stream semaphore.
    private sealed class Publisher(InMemoryStream<TIdentity> stream, TIdentity identity, Transaction? transaction)
        : IPublisher
    {
        Task IPublisher.Publish(CancellationToken cancellationToken, params IEnumerable<Event> events)
        {
            StoredEvent[] batch = [.. events.Select(message => new StoredEvent(message, identity))];

            cancellationToken.ThrowIfCancellationRequested();

            if (batch.Length == 0)
            {
                return Task.CompletedTask;
            }

            ImmutableDictionary<TIdentity, ulong> revisions = (transaction?.Revisions ?? stream._revisions).SetItem(identity, batch[^1].Revision);

            if (transaction is null)
            {
                stream._events.AddRange(batch);
                stream._revisions = revisions;
            }
            else
            {
                transaction.Events = transaction.Events.AddRange(batch);
                transaction.Revisions = revisions;
            }

            return Task.CompletedTask;
        }
    }
}