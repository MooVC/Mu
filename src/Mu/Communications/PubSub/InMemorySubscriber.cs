namespace Mu.Communications.PubSub;

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Channels;
using Light.GuardClauses;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Mu.Communications.Mediation;
using Mu.Communications.Messaging;
using static Mu.Communications.PubSub.InMemorySubscriber_Resources;

/// <summary>
/// Reads events from an in-memory channel and notifies subscribers.
/// </summary>
/// <param name="channel">The channel from which to read events.</param>
/// <param name="logger">The logger that records delivery attempts and failures.</param>
/// <remarks>Use this subscriber for testing only.</remarks>
public sealed partial class InMemorySubscriber(ChannelReader<Event> channel, ILogger<InMemorySubscriber> logger)
    : BackgroundService,
      ISubscriber
{
    private readonly ChannelReader<Event> _channel = channel.MustNotBeNull(message: ConstructorChannelRequired);
    private readonly ILogger<InMemorySubscriber> _logger = logger.MustNotBeNull(message: ConstructorLoggerRequired);

    /// <inheritdoc/>
    public event ISubscriber.EventReceivedHandler? Received;

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (Event @event in _channel.ReadAllAsync(stoppingToken))
        {
            try
            {
                LogExecutionRequested(_logger, @event);

                await (Received?.Invoke(this, @event, stoppingToken) ?? Task.CompletedTask);

                LogExecutionSucceeded(_logger, @event);
            }
            catch (Exception cause)
            {
                LogExecutionFailed(_logger, @event, cause);
            }
        }
    }

    [LoggerMessage(EventId = 3, Level = LogLevel.Error, Message = "Failed to handle receipt of `{Event}`")]
    private static partial void LogExecutionFailed(ILogger logger, Event @event, Exception exception);

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Attempting to notify subscribers of `{Event}`")]
    private static partial void LogExecutionRequested(ILogger logger, Event @event);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Successfully notified subscribers of `{Event}`")]
    private static partial void LogExecutionSucceeded(ILogger logger, Event @event);
}