namespace Mu.Communications.PubSub.InMemoryPublisherTests;

using System.Threading.Channels;
using Light.GuardClauses.Exceptions;
using Mu.Communications.Messaging;
using Mu.Testing;

public sealed class WhenPublishIsCalled
{
    [Test]
    public async Task GivenEventsThenWritesEventsToChannel()
    {
        // Arrange
        var channel = Channel.CreateUnbounded<Event>();
        Event @event = TestData.CreateEvent();
        var subject = new InMemoryPublisher(channel.Writer);

        // Act
        await subject.Publish(CancellationToken.None, @event);

        // Assert
        bool read = channel.Reader.TryRead(out Event? result);
        _ = await Assert.That(read).IsTrue();
        _ = await Assert.That(result).IsSameReferenceAs(@event);
    }

    [Test]
    public async Task GivenClosedChannelThenThrowsInvalidOperationException()
    {
        // Arrange
        const string expectedHeading = "The following events failed to be published to the channel:";
        Event @event = TestData.CreateEvent();
        string expectedMessage = $"{expectedHeading}{Environment.NewLine}{Environment.NewLine}{@event}";
        var channel = Channel.CreateUnbounded<Event>();
        channel.Writer.Complete();
        var subject = new InMemoryPublisher(channel.Writer);

        // Act
        Exception? exception = Capture(() => subject.Publish(CancellationToken.None, @event));

        // Assert
        _ = await Assert.That(exception).IsTypeOf<InvalidOperationException>();
        _ = await Assert.That(exception!.Message).IsEqualTo(expectedMessage);
    }

    [Test]
    public async Task GivenNullCollectionThenRejectsTheEventsBeforeWritingToTheChannel()
    {
        // Arrange
        var channel = Channel.CreateUnbounded<Event>();
        var subject = new InMemoryPublisher(channel.Writer);
        IEnumerable<Event> events = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => subject.Publish(CancellationToken.None, events));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(events));
        _ = await Assert.That(error!.Message).StartsWith(InMemoryPublisher_Resources.PublishEventsRequired);
        _ = await Assert.That(channel.Reader.TryRead(out _)).IsFalse();
    }

    [Test]
    public async Task GivenNullEventAfterAValidEventThenRejectsTheEntireBatchBeforeWritingToTheChannel()
    {
        // Arrange
        var channel = Channel.CreateUnbounded<Event>();
        var subject = new InMemoryPublisher(channel.Writer);
        IEnumerable<Event> events = [TestData.CreateEvent(), null!];

        // Act
        ExistingItemException? error = await Assert.ThrowsAsync<ExistingItemException>(() => subject.Publish(CancellationToken.None, events));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(events));
        _ = await Assert.That(error!.Message).StartsWith(InMemoryPublisher_Resources.PublishEventRequired);
        _ = await Assert.That(channel.Reader.TryRead(out _)).IsFalse();
    }

    [Test]
    public async Task GivenCanceledTokenThenWritesNoEventsToTheChannel()
    {
        // Arrange
        var channel = Channel.CreateUnbounded<Event>();
        var subject = new InMemoryPublisher(channel.Writer);
        var token = new CancellationToken(canceled: true);
        Event @event = TestData.CreateEvent();

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => subject.Publish(token, @event));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
        _ = await Assert.That(channel.Reader.TryRead(out _)).IsFalse();
    }

    private static Exception? Capture(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            return exception;
        }

        return default;
    }
}