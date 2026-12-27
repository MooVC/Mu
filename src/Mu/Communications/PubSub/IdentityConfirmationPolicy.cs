namespace Mu.Communications.PubSub;

using Light.GuardClauses;
using Mu.Communications.Messaging;
using Mu.Modelling.Behavior;
using Mu.Modelling.Services;
using Mu.Modelling.State;
using static Mu.Communications.PubSub.IdentityConfirmationPolicy_Resources;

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
    private readonly IAllocator<TIdentity> _allocator = allocator.MustNotBeNull(message: ConstructorAllocatorRequired);

    /// <inheritdoc/>
    public Task Apply(Event<TFact, TIdentity> @event, CancellationToken cancellationToken)
    {
        _ = @event.MustNotBeNull(message: ApplyEventRequired);

        cancellationToken.ThrowIfCancellationRequested();

        return _allocator
            .Confirm(@event.Origin, cancellationToken)
            .AsTask();
    }
}