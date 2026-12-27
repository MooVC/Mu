namespace Mu.Communications.PubSub;

using Mu.Communications.Messaging;

/// <summary>
/// Publishes domain events to subscribers.
/// </summary>
public interface IPublisher
{
    /// <summary>
    /// Publishes a batch of domain events.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel publication.</param>
    /// <param name="events">The events to publish.</param>
    /// <returns>A task that completes when publication finishes.</returns>
    Task Publish(CancellationToken cancellationToken, params IEnumerable<Event> events);
}