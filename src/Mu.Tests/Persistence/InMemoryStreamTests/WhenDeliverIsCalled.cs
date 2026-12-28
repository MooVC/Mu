namespace Mu.Persistence.InMemoryStreamTests;

using System.Collections.Immutable;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;
using Mu.Testing;

public sealed partial class WhenDeliverIsCalled
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

    private readonly InMemoryStream<Guid> _stream = new();
    private readonly Subscription _subscription = new("audit", typeof(TestData.TestFact), retryDelay: TimeSpan.Zero);

    [Test]
    [Arguments("subscription")]
    [Arguments("deliver")]
    public async Task GivenNullArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Subscription subscription = missing == nameof(subscription) ? default! : _subscription;
        Func<Event, CancellationToken, Task> deliver = missing == nameof(deliver) ? default! : Acknowledge;

        string expected = missing == nameof(subscription)
            ? InMemoryStream_Resources.DeliverSubscriptionRequired
            : InMemoryStream_Resources.DeliverCallbackRequired;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _stream.Deliver(subscription, deliver, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error!.Message).StartsWith(expected);
    }

    [Test]
    public async Task GivenCanceledTokenThenDoesNotInvokeTheCallbackOrAdvance()
    {
        // Arrange
        var token = new CancellationToken(canceled: true);
        _ = await _stream.Initiate([new TestData.TestFact()], TestData.Identity, CancellationToken.None);
        Func<Event, CancellationToken, Task> deliver = Substitute.For<Func<Event, CancellationToken, Task>>();

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _stream.Deliver(_subscription, deliver, token));

        DeliveryStatus retry = await _stream.Deliver(_subscription, Acknowledge, CancellationToken.None);

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
        _ = await Assert.That(deliver.ReceivedCalls()).IsEmpty();
        _ = await Assert.That(retry).IsEqualTo(DeliveryStatus.Delivered);
    }

    [Test]
    public async Task GivenCommittedHistoryThenDeliversOneMatchingEventInOrderPerSubscription()
    {
        // Arrange
        var distinct = new Subscription("billing", _subscription.Fact);
        var alternate = new Subscription(_subscription.Name, typeof(TestData.AlternateFact));
        var equivalent = new Subscription(_subscription.Name, _subscription.Fact);
        var observed = new List<Event>();
        var first = new TestData.TestFact();
        var second = new TestData.TestFact(TestData.AlternateValue);
        var other = new TestData.AlternateFact();
        _ = await _stream.Initiate([first, other], TestData.Identity, CancellationToken.None);
        _ = await _stream.Initiate([second], TestData.AlternateIdentity, CancellationToken.None);
        ImmutableArray<Event> history = await _stream.Find(new(), CancellationToken.None);

        // Act
        DeliveryStatus initial = await _stream.Deliver(_subscription, Observe, CancellationToken.None);
        DeliveryStatus next = await _stream.Deliver(equivalent, Observe, CancellationToken.None);
        DeliveryStatus drained = await _stream.Deliver(_subscription, Observe, CancellationToken.None);
        DeliveryStatus separate = await _stream.Deliver(distinct, Observe, CancellationToken.None);
        DeliveryStatus filtered = await _stream.Deliver(alternate, Observe, CancellationToken.None);

        // Assert
        _ = await Assert.That(initial).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(next).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(drained).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(separate).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(filtered).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(observed.SequenceEqual([history[0], history[2], history[0], history[1]])).IsTrue();

        Task Observe(Event message, CancellationToken cancellationToken)
        {
            observed.Add(message);

            return Task.CompletedTask;
        }
    }

    [Test]
    public async Task GivenDerivedFactThenAConsumerOfTheBaseFactDoesNotReceiveIt()
    {
        // Arrange
        var principal = new Subscription("audit", typeof(ParentFact));
        var specialized = new Subscription("audit", typeof(ChildFact));
        _ = await _stream.Initiate([new ChildFact(TestData.DefaultValue)], TestData.Identity, CancellationToken.None);

        // Act
        DeliveryStatus skipped = await _stream.Deliver(principal, Acknowledge, CancellationToken.None);
        DeliveryStatus delivered = await _stream.Deliver(specialized, Acknowledge, CancellationToken.None);

        // Assert
        _ = await Assert.That(skipped).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(delivered).IsEqualTo(DeliveryStatus.Delivered);
    }

    [Test]
    public async Task GivenIdleSubscriptionThenReadsLaterAppendsFromTheSameStream()
    {
        // Arrange
        DateTimeOffset initial = await _stream.Initiate([new TestData.AlternateFact()], TestData.Identity, CancellationToken.None);
        DeliveryStatus empty = await _stream.Deliver(_subscription, Acknowledge, CancellationToken.None);

        // Act
        _ = await _stream.Append([new TestData.TestFact()], TestData.Identity, new(initial, 1), CancellationToken.None);
        DeliveryStatus appended = await _stream.Deliver(_subscription, Acknowledge, CancellationToken.None);

        // Assert
        _ = await Assert.That(empty).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(appended).IsEqualTo(DeliveryStatus.Delivered);
    }

    [Test]
    public async Task GivenFailedAttemptThenWaitsUntilTheRetryIsDueBeforeTryingTheSameEventAgain()
    {
        // Arrange
        var delay = TimeSpan.FromMinutes(1);
        DateTimeOffset now = TestData.CommittedAt;
        TimeProvider clock = Substitute.For<TimeProvider>();
        _ = clock.GetUtcNow().Returns(_ => now);
        using var semaphore = new SemaphoreSlim(1, 1);
        var stream = new InMemoryStream<Guid>(semaphore, clock);
        var subscription = new Subscription(_subscription.Name, _subscription.Fact, retryDelay: delay);
        var observed = new List<ulong>();
        _ = await stream.Initiate([new TestData.TestFact(), new TestData.TestFact()], TestData.Identity, CancellationToken.None);

        // Act
        DeliveryStatus failed = await stream.Deliver(subscription, Observe, CancellationToken.None);
        now += delay - TimeSpan.FromTicks(1);
        DeliveryStatus waiting = await stream.Deliver(subscription, Observe, CancellationToken.None);
        now += TimeSpan.FromTicks(1);
        DeliveryStatus retry = await stream.Deliver(subscription, Observe, CancellationToken.None);
        DeliveryStatus next = await stream.Deliver(subscription, Observe, CancellationToken.None);

        // Assert
        _ = await Assert.That(failed).IsEqualTo(DeliveryStatus.Retrying);
        _ = await Assert.That(waiting).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(retry).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(next).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(observed.SequenceEqual([1UL, 1UL, 2UL])).IsTrue();
        _ = await Assert.That(await stream.GetDeadLetters(subscription, CancellationToken.None)).IsEmpty();

        Task Observe(Event message, CancellationToken cancellationToken)
        {
            observed.Add(message.Revision.Number);

            return observed.Count == 1 ? throw new InvalidOperationException() : Task.CompletedTask;
        }
    }

    private static Task Acknowledge(Event message, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}