namespace Mu.Communications.PubSub;

using Mu.Communications.Messaging;

/// <summary>
/// Publishes a batch of domain events. Persistence providers publish inside the stream transaction.
/// Each subscriber independently receives the committed events through its delivery store.
/// </summary>
public interface IPublisher
{
    /// <summary>
    /// Publishes a batch of domain events.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel publication.</param>
    /// <param name="events">The events to publish.</param>
    /// <returns>A task that completes when the batch has been accepted. An enclosing transaction controls visibility.</returns>
    Task Publish(CancellationToken cancellationToken, params IEnumerable<Event> events);
}