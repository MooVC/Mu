namespace Mu.Communications.PubSub;

using Microsoft.Extensions.Hosting;
using Mu.Communications.Messaging;

/// <summary>
/// Represents a hosted subscriber that receives published events.
/// </summary>
public interface ISubscriber
    : IHostedService
{
    /// <summary>
    /// Handles an event delivered by a subscriber.
    /// </summary>
    /// <param name="sender">The subscriber that received the event.</param>
    /// <param name="event">The published event.</param>
    /// <param name="cancellationToken">The token used to cancel processing.</param>
    /// <returns>A task that completes when the handler finishes processing the event.</returns>
    public delegate Task EventReceivedHandler(ISubscriber sender, Event @event, CancellationToken cancellationToken);

    /// <summary>
    /// Occurs when the subscriber receives a published event.
    /// </summary>
    event EventReceivedHandler Received;
}