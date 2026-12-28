namespace Mu.Communications.PubSub;

using Light.GuardClauses;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Mu.Composition;
using static Mu.Communications.PubSub.DeliveryWorker_Resources;

/// <summary>
/// Starts and stops an independent background subscriber for each registered subscription.
/// </summary>
/// <param name="composition">The application context used to resolve the dispatcher.</param>
/// <param name="logger">The logger for polling and delivery failures.</param>
internal sealed partial class DeliveryWorker(CompositionContext composition, ILogger<DeliveryWorker> logger)
    : IDisposable,
      IHostedService
{
    private static readonly Action<ILogger, string, Type, DeliveryStatus, Exception?> _attemptFailed =
        LoggerMessage.Define<string, Type, DeliveryStatus>(LogLevel.Warning, new EventId(1), RunAttemptFailed);

    private static readonly Action<ILogger, string, Type, Exception?> _pollFailed =
        LoggerMessage.Define<string, Type>(LogLevel.Error, new EventId(2), RunPollFailed);

    private readonly CompositionContext _composition = composition.MustNotBeNull(message: ConstructorCompositionRequired);
    private readonly ILogger<DeliveryWorker> _logger = logger.MustNotBeNull(message: ConstructorLoggerRequired);

    private Subscriber[] _subscribers = [];

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (Subscriber subscriber in _subscribers)
        {
            subscriber.Dispose();
        }
    }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_composition.Container.ContainerScope.GetItem(typeof(Dispatcher)) is not Dispatcher dispatcher)
        {
            return;
        }

        await dispatcher.Verify().ConfigureAwait(false);

        _subscribers = [.. dispatcher.Subscriptions.Select(subscription => new Subscriber(dispatcher, subscription, _logger))];

        foreach (Subscriber subscriber in _subscribers)
        {
            await subscriber.StartAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.WhenAll(_subscribers.Select(subscriber => subscriber.StopAsync(cancellationToken)));
    }
}