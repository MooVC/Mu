namespace Mu.Communications.PubSub;

/// <summary>
/// Provides manual access to the subscriptions managed by the Mu host.
/// </summary>
public interface IDispatcher
{
    /// <summary>Gets the active subscriptions, including their stable names for dead-letter operations.</summary>
    /// <value>The registered subscriptions and their fact filters, or an empty collection when no policies are registered.</value>
    IReadOnlyCollection<Subscription> Subscriptions { get; }

    /// <summary>
    /// Attempts at most one event per active subscription. The Mu host polls automatically.
    /// </summary>
    /// <param name="cancellationToken">A token that can cancel delivery.</param>
    /// <returns>The number of attempted deliveries, including failures.</returns>
    Task<int> Dispatch(CancellationToken cancellationToken);
}