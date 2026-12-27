namespace Mu.Communications.PubSub;

using System.Collections.Generic;
using Light.GuardClauses;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Mu.Communications.Messaging;
using static Mu.Communications.PubSub.InMemoryPolicyApplicator_Resources;

/// <summary>
/// Starts the subscribers and applies matching policies in a separate scope for each event.
/// </summary>
/// <param name="directory">The directory used to resolve policies for each event.</param>
/// <param name="factory">The factory that creates a service scope for each event.</param>
/// <param name="subscribers">The subscribers that deliver published events.</param>
public sealed class InMemoryPolicyApplicator(IPolicyDirectory directory, IServiceScopeFactory factory, IEnumerable<ISubscriber> subscribers)
    : IHostedService
{
    private readonly IPolicyDirectory _directory = directory.MustNotBeNull(message: ConstructorDirectoryRequired);
    private readonly IServiceScopeFactory _factory = factory.MustNotBeNull(message: ConstructorFactoryRequired);
    private readonly IEnumerable<ISubscriber> _subscribers = subscribers.MustNotBeNull(message: ConstructorSubscribersRequired);

    /// <inheritdoc/>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        foreach (ISubscriber subscriber in _subscribers)
        {
            _ = subscriber.MustNotBeNull(message: StartAsyncSubscriberRequired);
            subscriber.Received += OnReceived;

            await subscriber
                .StartAsync(cancellationToken)
                .ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        foreach (ISubscriber subscriber in _subscribers)
        {
            _ = subscriber.MustNotBeNull(message: StopAsyncSubscriberRequired);
            subscriber.Received -= OnReceived;

            await subscriber
                .StopAsync(cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private async Task OnReceived(ISubscriber sender, Event @event, CancellationToken cancellationToken)
    {
        using AsyncServiceScope scope = _factory.CreateAsyncScope();

        IPolicy? policy = _directory.Find(@event, scope.ServiceProvider);

        if (policy is null)
        {
            return;
        }

        await policy
            .Apply(@event, cancellationToken)
            .ConfigureAwait(false);
    }
}