namespace Mu.Communications.PubSub;

using Mu.Communications.Messaging;
using Mu.Modelling.Behavior;
using Mu.Modelling.Services;
using Mu.Modelling.State;

/// <summary>
/// Confirms an allocated aggregate identity when its fact is published.
/// </summary>
/// <typeparam name="TAggregate">The aggregate that emitted the fact.</typeparam>
/// <typeparam name="TFact">The type of fact carried by the event.</typeparam>
/// <typeparam name="TIdentity">The type of the aggregate identity.</typeparam>
/// <param name="allocator">The allocator that confirms the identity and revision of the event origin.</param>
public sealed class IdentityConfirmationPolicy<TAggregate, TFact, TIdentity>(IAllocator<TIdentity> allocator)
    : IPolicy<TFact, TIdentity>
    where TAggregate : Aggregate, new()
    where TFact : Fact<TAggregate>
    where TIdentity : struct
{
    /// <inheritdoc/>
    public Task Apply(Event<TFact, TIdentity> @event, CancellationToken cancellationToken)
    {
        return allocator
            .Confirm(@event.Origin, cancellationToken)
            .AsTask();
    }
}