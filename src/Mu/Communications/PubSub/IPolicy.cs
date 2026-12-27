namespace Mu.Communications.PubSub;

using Mu.Communications.Messaging;

/// <summary>
/// Processes published events without requiring the caller to know the fact type.
/// </summary>
public interface IPolicy
{
    /// <summary>
    /// Applies the policy to a published event.
    /// </summary>
    /// <param name="event">The event to process.</param>
    /// <param name="cancellationToken">The token used to cancel processing.</param>
    /// <returns>A task that completes when the policy finishes processing the event.</returns>
    Task Apply(Event @event, CancellationToken cancellationToken);
}