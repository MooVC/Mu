namespace Mu.Persistence.InMemoryStreamTests;

using Mu.Communications.Messaging;
using Mu.Communications.PubSub;
using Mu.Testing;

public sealed class WhenRetryIsCalled
{
    private readonly InMemoryStream<Guid> _stream = new();
    private readonly Subscription _subscription = new("audit", typeof(TestData.TestFact), maxAttempts: 2, retryDelay: TimeSpan.Zero);

    [Test]
    public async Task GivenNullSubscriptionThenIdentifiesTheArgument()
    {
        // Arrange
        Subscription subscription = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _stream.Retry(subscription, 1, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(subscription));
        _ = await Assert.That(error!.Message).StartsWith(InMemoryStream_Resources.RetrySubscriptionRequired);
    }

    [Test]
    [Arguments(0L)]
    [Arguments(-1L)]
    public async Task GivenNonPositivePositionThenIdentifiesTheArgument(long position)
    {
        // Arrange
        Subscription subscription = _subscription;

        // Act
        ArgumentOutOfRangeException? error = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _stream.Retry(subscription, position, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(position));
        _ = await Assert.That(error!.Message).StartsWith(InMemoryStream_Resources.RetryPositionRequired);
    }

    [Test]
    public async Task GivenCanceledTokenThenDoesNotRemoveTheDeadLetter()
    {
        // Arrange
        var token = new CancellationToken(canceled: true);
        _ = await _stream.Initiate([new TestData.TestFact()], TestData.Identity, CancellationToken.None);
        _ = await _stream.Deliver(_subscription, Fail, CancellationToken.None);
        _ = await _stream.Deliver(_subscription, Fail, CancellationToken.None);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => _stream.Retry(_subscription, 1, token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
        _ = await Assert.That(await _stream.GetDeadLetters(_subscription, CancellationToken.None)).HasSingleItem();
    }

    [Test]
    public async Task GivenPoisonEventThenResetsItsAttemptsWithoutReplayingLaterSuccesses()
    {
        // Arrange
        var observed = new List<ulong>();
        _ = await _stream.Initiate([new TestData.TestFact(), new TestData.TestFact(), new TestData.TestFact()], TestData.Identity, CancellationToken.None);
        _ = await _stream.Deliver(_subscription, Fail, CancellationToken.None);
        DeliveryStatus exhausted = await _stream.Deliver(_subscription, Fail, CancellationToken.None);
        _ = await _stream.Deliver(_subscription, Observe, CancellationToken.None);
        DeadLetter letter = (await _stream.GetDeadLetters(_subscription, CancellationToken.None)).Single();

        // Act
        bool unknown = await _stream.Retry(_subscription, long.MaxValue, CancellationToken.None);
        bool requeued = await _stream.Retry(_subscription, letter.Position, CancellationToken.None);
        bool duplicate = await _stream.Retry(_subscription, letter.Position, CancellationToken.None);
        DeliveryStatus retry = await _stream.Deliver(_subscription, Fail, CancellationToken.None);
        _ = await _stream.Deliver(_subscription, Observe, CancellationToken.None);
        _ = await _stream.Deliver(_subscription, Observe, CancellationToken.None);
        DeliveryStatus drained = await _stream.Deliver(_subscription, Observe, CancellationToken.None);

        // Assert
        _ = await Assert.That(exhausted).IsEqualTo(DeliveryStatus.DeadLettered);
        _ = await Assert.That(unknown).IsFalse();
        _ = await Assert.That(requeued).IsTrue();
        _ = await Assert.That(duplicate).IsFalse();
        _ = await Assert.That(retry).IsEqualTo(DeliveryStatus.Retrying);
        _ = await Assert.That(observed.SequenceEqual([2UL, 1UL, 3UL])).IsTrue();
        _ = await Assert.That(drained).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(await _stream.GetDeadLetters(_subscription, CancellationToken.None)).IsEmpty();

        Task Observe(Event message, CancellationToken cancellationToken)
        {
            observed.Add(message.Revision.Number);

            return Task.CompletedTask;
        }
    }

    private static Task Fail(Event message, CancellationToken cancellationToken)
    {
        throw new InvalidOperationException();
    }
}