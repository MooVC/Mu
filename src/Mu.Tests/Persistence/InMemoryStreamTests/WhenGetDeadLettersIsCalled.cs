namespace Mu.Persistence.InMemoryStreamTests;

using System.Collections.Immutable;
using Mu.Communications.PubSub;
using Mu.Testing;

public sealed class WhenGetDeadLettersIsCalled
{
    [Test]
    public async Task GivenMissingSubscriptionThenIdentifiesTheArgument()
    {
        // Arrange
        var stream = new InMemoryStream<Guid>();
        Subscription subscription = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            stream.GetDeadLetters(subscription, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(subscription));
        _ = await Assert.That(error!.Message).StartsWith(InMemoryStream_Resources.GetDeadLettersSubscriptionRequired);
    }

    [Test]
    public async Task GivenCanceledTokenThenCancelsTheRead()
    {
        // Arrange
        var stream = new InMemoryStream<Guid>();
        var subscription = new Subscription("audit", typeof(TestData.TestFact));
        var token = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => stream.GetDeadLetters(subscription, token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
    }

    [Test]
    public async Task GivenExhaustedAttemptsThenReportsOnlyTheSubscriptionFailuresInPositionOrder()
    {
        // Arrange
        const int maxAttempts = 2;
        TimeProvider clock = Substitute.For<TimeProvider>();
        _ = clock.GetUtcNow().Returns(TestData.CommittedAt);
        using var semaphore = new SemaphoreSlim(1, 1);
        var stream = new InMemoryStream<Guid>(semaphore, clock);
        var subscription = new Subscription("audit", typeof(TestData.TestFact), maxAttempts, TimeSpan.Zero);
        var differentConsumer = new Subscription("metrics", subscription.Fact);
        var differentFact = new Subscription(subscription.Name, typeof(TestData.AlternateFact));
        _ = await stream.Initiate([new TestData.AlternateFact(), new TestData.TestFact()], TestData.Identity, CancellationToken.None);
        _ = await stream.Initiate([new TestData.TestFact()], TestData.AlternateIdentity, CancellationToken.None);

        for (int attempt = 0; attempt < maxAttempts * 2; attempt++)
        {
            _ = await stream.Deliver(subscription, (_, _) => throw new InvalidOperationException("Private details"), CancellationToken.None);
        }

        // Act
        ImmutableArray<DeadLetter> letters = await stream.GetDeadLetters(subscription, CancellationToken.None);

        // Assert
        _ = await Assert.That(letters.Select(letter => letter.Position).SequenceEqual([2L, 3L])).IsTrue();
        _ = await Assert.That(letters.All(letter => letter.Attempts == maxAttempts)).IsTrue();
        _ = await Assert.That(letters.All(letter => letter.FailedAt == TestData.CommittedAt)).IsTrue();
        _ = await Assert.That(letters.All(letter => letter.Error == typeof(InvalidOperationException).FullName)).IsTrue();
        _ = await Assert.That(await stream.GetDeadLetters(differentConsumer, CancellationToken.None)).IsEmpty();
        _ = await Assert.That(await stream.GetDeadLetters(differentFact, CancellationToken.None)).IsEmpty();
    }
}