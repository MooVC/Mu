namespace Mu.Communications.PubSub;

using System;
using Light.GuardClauses;
using MooVC;
using Mu.Communications.Messaging;
using Mu.Modelling.Behavior;
using static Mu.Communications.PubSub.Policy_Resources;

/// <summary>
/// Applies all registered policies for a specific fact and aggregate identity type.
/// </summary>
/// <typeparam name="TFact">The type of fact carried by the event.</typeparam>
/// <typeparam name="TIdentity">The type of the aggregate identity.</typeparam>
/// <param name="services">The policies to invoke for each matching event.</param>
internal sealed class Policy<TFact, TIdentity>(IEnumerable<IPolicy<TFact, TIdentity>> services)
    : IPolicy
    where TFact : Fact
    where TIdentity : struct
{
    private readonly IEnumerable<IPolicy<TFact, TIdentity>> _services = services.MustNotBeNull(message: ConstructorServicesRequired);

    /// <inheritdoc/>
    public async Task Apply(Event @event, CancellationToken cancellationToken)
    {
        _ = @event.MustNotBeNull(message: ApplyEventRequired);

        cancellationToken.ThrowIfCancellationRequested();

        if (@event is not Event<TFact, TIdentity> expected)
        {
            throw new InvalidCastException(ApplyEventTypeRequired.Format(typeof(TFact).Name, typeof(TIdentity).Name));
        }

        IEnumerable<Task> policies = _services.Select(service => service.Apply(expected, cancellationToken));

        await Task
            .WhenAll(policies)
            .ConfigureAwait(false);
    }
}