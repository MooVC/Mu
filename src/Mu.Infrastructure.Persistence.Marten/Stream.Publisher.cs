namespace Mu.Infrastructure.Persistence.Marten;

using global::Marten;
using global::Marten.Services;
using Mu.Communications.PubSub;
using Event = Mu.Communications.Messaging.Event;

public sealed partial class Stream<TAggregate, TIdentity>
{
    // The Marten event log is both the aggregate history and the durable publication source.
    private sealed class Publisher(Stream<TAggregate, TIdentity> stream, string key, ulong expected) : IPublisher
    {
        async Task IPublisher.Publish(CancellationToken cancellationToken, params IEnumerable<Event> events)
        {
            cancellationToken.ThrowIfCancellationRequested();

            object[] batch = [.. events.Select(message => stream.Encode(message.Fact, message.CommittedAt))];

            await using IDocumentSession session = stream.Current is { } transaction
                ? stream._store.LightweightSession(SessionOptions.ForTransaction(transaction, shouldAutoCommit: false))
                : stream._store.LightweightSession();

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
        }
    }
}