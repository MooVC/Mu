namespace Mu.Communications.PubSub;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Mu.Communications.Messaging;

internal sealed partial class DeliveryWorker
{
    private sealed class Subscriber
        : BackgroundService,
          ISubscriber
    {
        private readonly Dispatcher _dispatcher;
        private readonly ILogger _logger;
        private readonly Subscription _subscription;

        internal Subscriber(Dispatcher dispatcher, Subscription subscription, ILogger logger)
        {
            _dispatcher = dispatcher;
            _logger = logger;
            _subscription = subscription;
            dispatcher.Subscribe(subscription, this);
        }

        /// <inheritdoc />
        public event ISubscriber.EventReceivedHandler? Received;

        /// <inheritdoc />
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            TimeSpan interval = _dispatcher.Options.PollInterval;

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    DeliveryStatus result = await _dispatcher.Deliver(_subscription, stoppingToken, Receive).ConfigureAwait(false);

                    if (result is DeliveryStatus.Retrying or DeliveryStatus.DeadLettered)
                    {
                        _attemptFailed(_logger, _subscription.Name, _subscription.Fact, result, default);
                    }

                    if (result != DeliveryStatus.Idle)
                    {
                        continue;
                    }
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                {
                    // A storage failure leaves this subscription's next event pending.
                    _pollFailed(_logger, _subscription.Name, _subscription.Fact, exception);
                }

                await Task.Delay(interval, stoppingToken).ConfigureAwait(false);
            }
        }

        private Task Receive(Event @event, CancellationToken cancellationToken)
        {
            return Received!(this, @event, cancellationToken);
        }
    }
}