namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using System.Collections.Immutable;
using global::Marten;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;
using Mu.Modelling.State;

[Category("Integration")]
[Explicit]
[ClassDataSource<PostgreSqlDatabase>(Shared = SharedType.PerAssembly)]
public sealed partial class WhenDeliverIsCalled(PostgreSqlDatabase database)
{
    private const int Amount = 25;
    private const string Consumer = "account-balance";

    private static readonly Subscription _credits = new(Consumer, typeof(Account.Credited), retryDelay: TimeSpan.Zero);

    [Test]
    public async Task GivenACommittedFactThenPreservesItsOriginAndTracksEachSubscriptionAcrossRestarts()
    {
        // Arrange
        const ulong revision = 2;
        var other = new Subscription("audit", typeof(Account.Credited));
        var closures = new Subscription(Consumer, typeof(Account.Closed));
        var closed = new Account.Closed(Guid.NewGuid(), DateTimeOffset.UtcNow);
        var credit = new Account.Credited(Amount);
        string schema = PostgreSqlDatabase.NewSchema();
        var identity = Guid.NewGuid();
        var received = new List<Event>();
        DateTimeOffset timestamp;
        DeliveryStatus first;

        await using (IDocumentStore documents = database.OpenStore(schema))
        {
            var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
            var separate = new Stream<Account, Guid>(documents, "other", Account.FactTypes);
            _ = await separate.Initiate([new Account.Credited(Amount)], identity, CancellationToken.None);
            timestamp = await subject.Initiate([closed, credit], identity, CancellationToken.None);
            first = await subject.Deliver(_credits, Receive, CancellationToken.None);
        }

        // Act
        await using IDocumentStore restarted = database.OpenStore(schema);
        var reader = new Stream<Account, Guid>(restarted, Account.Category, Account.FactTypes);
        DeliveryStatus duplicate = await reader.Deliver(_credits, Receive, CancellationToken.None);
        DeliveryStatus independent = await reader.Deliver(other, Receive, CancellationToken.None);
        DeliveryStatus distinct = await reader.Deliver(closures, Receive, CancellationToken.None);

        // Assert
        _ = await Assert.That(first).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(duplicate).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(independent).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(distinct).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(received.Count).IsEqualTo(3);
        var message = (Event<Account.Credited, Guid>)received[0];
        _ = await Assert.That(message.Fact).IsEqualTo(credit);
        _ = await Assert.That(message.Origin).IsEqualTo(new Reference<Guid>(identity, revision));
        _ = await Assert.That(message.CommittedAt).IsEqualTo(timestamp);
        _ = await Assert.That(received[1].Fact).IsEqualTo(credit);
        _ = await Assert.That(received[2].Fact).IsEqualTo(closed);

        Task Receive(Event message, CancellationToken token)
        {
            received.Add(message);

            return Task.CompletedTask;
        }
    }

    [Test]
    public async Task GivenRepeatedFailureThenRetriesInOrderAndOnlyRequeuesTheSelectedDeadLetter()
    {
        // Arrange
        const int limit = 2;
        var subscription = new Subscription(Consumer, typeof(Account.Credited), limit, TimeSpan.Zero);
        var first = new Account.Credited(Amount);
        var second = new Account.Credited(Amount * 2);
        var attempts = new List<Guid>();
        string schema = PostgreSqlDatabase.NewSchema();
        bool failing = true;
        DeliveryStatus pending;

        await using (IDocumentStore documents = database.OpenStore(schema))
        {
            var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
            _ = await subject.Initiate([first, second], Guid.NewGuid(), CancellationToken.None);
            pending = await subject.Deliver(subscription, Receive, CancellationToken.None);
        }

        // Act
        await using IDocumentStore restarted = database.OpenStore(schema);
        var reader = new Stream<Account, Guid>(restarted, Account.Category, Account.FactTypes);
        DeliveryStatus exhausted = await reader.Deliver(subscription, Receive, CancellationToken.None);
        failing = false;
        DeliveryStatus advanced = await reader.Deliver(subscription, Receive, CancellationToken.None);
        ImmutableArray<DeadLetter> failed = await reader.GetDeadLetters(subscription, CancellationToken.None);
        DeadLetter letter = failed.Single();
        bool requeued = await reader.Retry(subscription, letter.Position, CancellationToken.None);
        bool repeated = await reader.Retry(subscription, letter.Position, CancellationToken.None);
        DeliveryStatus retried = await reader.Deliver(subscription, Receive, CancellationToken.None);
        DeliveryStatus finished = await reader.Deliver(subscription, Receive, CancellationToken.None);

        // Assert
        _ = await Assert.That(pending).IsEqualTo(DeliveryStatus.Retrying);
        _ = await Assert.That(exhausted).IsEqualTo(DeliveryStatus.DeadLettered);
        _ = await Assert.That(advanced).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(letter.Attempts).IsEqualTo(limit);
        _ = await Assert.That(letter.Error).IsEqualTo(typeof(InvalidOperationException).FullName);
        _ = await Assert.That(requeued).IsTrue();
        _ = await Assert.That(repeated).IsFalse();
        _ = await Assert.That(retried).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(finished).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(attempts.SequenceEqual([first.Identity, first.Identity, second.Identity, first.Identity])).IsTrue();
        _ = await Assert.That(await reader.GetDeadLetters(subscription, CancellationToken.None)).IsEmpty();

        Task Receive(Event message, CancellationToken token)
        {
            attempts.Add(message.Fact.Identity);

            return failing && message.Fact.Identity == first.Identity
                ? throw new InvalidOperationException("Sensitive failure details")
                : Task.CompletedTask;
        }
    }

    [Test]
    public async Task GivenAPolicyTimeoutThenCountsAnAttemptWhileDeliveryRemainsActive()
    {
        // Arrange
        const int limit = 2;
        var subscription = new Subscription(Consumer, typeof(Account.Credited), limit, TimeSpan.Zero);
        var timeout = new CancellationToken(canceled: true);
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
        _ = await subject.Initiate([new Account.Credited(Amount)], Guid.NewGuid(), CancellationToken.None);

        // Act
        DeliveryStatus first = await subject.Deliver(subscription, (_, _) => Task.FromCanceled(timeout), CancellationToken.None);
        DeliveryStatus last = await subject.Deliver(subscription, (_, _) => Task.FromCanceled(timeout), CancellationToken.None);

        // Assert
        _ = await Assert.That(first).IsEqualTo(DeliveryStatus.Retrying);
        _ = await Assert.That(last).IsEqualTo(DeliveryStatus.DeadLettered);
        DeadLetter letter = await Assert.That(await subject.GetDeadLetters(subscription, CancellationToken.None)).HasSingleItem();
        _ = await Assert.That(letter.Attempts).IsEqualTo(limit);
        _ = await Assert.That(letter.Error).IsEqualTo(typeof(TaskCanceledException).FullName);
    }

    [Test]
    public async Task GivenAFutureRetryThenKeepsSubsequentEventsPending()
    {
        // Arrange
        var subscription = new Subscription(Consumer, typeof(Account.Credited), retryDelay: TimeSpan.FromDays(1));
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
        _ = await subject.Initiate([new Account.Credited(Amount), new Account.Credited(Amount)], Guid.NewGuid(), CancellationToken.None);
        int calls = 0;

        // Act
        DeliveryStatus initial = await subject.Deliver(subscription, Fail, CancellationToken.None);
        DeliveryStatus next = await subject.Deliver(subscription, Fail, CancellationToken.None);

        // Assert
        _ = await Assert.That(initial).IsEqualTo(DeliveryStatus.Retrying);
        _ = await Assert.That(next).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(calls).IsEqualTo(1);
        _ = await Assert.That(await subject.GetDeadLetters(subscription, CancellationToken.None)).IsEmpty();

        Task Fail(Event message, CancellationToken token)
        {
            calls++;

            throw new InvalidOperationException();
        }
    }
}