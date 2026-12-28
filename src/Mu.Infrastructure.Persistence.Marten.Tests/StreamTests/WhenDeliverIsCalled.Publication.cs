namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using global::Marten;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;

public sealed partial class WhenDeliverIsCalled
{
    private static readonly Subscription _all = new(Consumer, typeof(Fact<Account>), maxAttempts: 1);

    [Test]
    public async Task GivenMixedBatchesWithoutSubscribersThenLateSubscribersResumeIndependentlyAcrossRestarts()
    {
        // Arrange
        const ulong initialRevision = 1;
        var aliases = new Dictionary<string, Type> { ["*"] = typeof(Account.Credited), ["null"] = typeof(Account.Closed) };
        var first = new Account.Credited(Amount);
        var second = new Account.Credited(Amount * 2);
        var last = new Account.Closed(Guid.NewGuid(), DateTimeOffset.UtcNow);
        var identity = Guid.NewGuid();
        string schema = PostgreSqlDatabase.NewSchema();
        DateTimeOffset initiated;
        DateTimeOffset appended;

        await using (IDocumentStore documents = database.OpenStore(schema))
        {
            var subject = new Stream<Account, Guid>(documents, Account.Category, aliases);
            var separate = new Stream<Account, Guid>(documents, "other", aliases);
            _ = await separate.Initiate([new Account.Credited(Amount)], identity, CancellationToken.None);
            initiated = await subject.Initiate([first], identity, CancellationToken.None);
            appended = await subject.Append([second, last], identity, new Revision(initiated, initialRevision), CancellationToken.None);
        }

        var received = new List<Event>();
        DeliveryStatus started;

        // Act
        await using (IDocumentStore late = database.OpenStore(schema))
        {
            var reader = new Stream<Account, Guid>(late, Account.Category, aliases);
            started = await reader.Deliver(_all, Receive, CancellationToken.None);
        }

        await using IDocumentStore restarted = database.OpenStore(schema);
        var consumer = new Stream<Account, Guid>(restarted, Account.Category, aliases);
        DeliveryStatus resumed = await consumer.Deliver(_all, Receive, CancellationToken.None);
        DeliveryStatus finished = await consumer.Deliver(_all, Receive, CancellationToken.None);
        DeliveryStatus exhausted = await consumer.Deliver(_all, Receive, CancellationToken.None);
        DeliveryStatus independent = await consumer.Deliver(_credits, Receive, CancellationToken.None);

        // Assert
        _ = await Assert.That(started).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(resumed).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(finished).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(exhausted).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(independent).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(received.Select(item => item.Fact).SequenceEqual([first, second, last, first])).IsTrue();
        _ = await Assert.That(received.Select(item => item.CommittedAt).SequenceEqual([initiated, appended, appended, initiated])).IsTrue();
        _ = await Assert.That(received.All(item => item.Ledger.Causation == item.Fact.Identity && item.Ledger.IsInitiator)).IsTrue();
        _ = await Assert.That(((Event<Account.Credited, Guid>)received[0]).Origin).IsEqualTo(new Reference<Guid>(identity, initialRevision));
        _ = await Assert.That(((Event<Account.Credited, Guid>)received[1]).Origin).IsEqualTo(new Reference<Guid>(identity, initialRevision + 1));
        _ = await Assert.That(((Event<Account.Closed, Guid>)received[2]).Origin).IsEqualTo(new Reference<Guid>(identity, initialRevision + 2));
        _ = await Assert.That(received[3]).IsEqualTo(received[0]);

        Task Receive(Event message, CancellationToken token)
        {
            received.Add(message);

            return Task.CompletedTask;
        }
    }

    [Test]
    public async Task GivenAnUnknownHistoricalAliasThenDeadLettersItUntilTheMappingIsRestored()
    {
        // Arrange
        var known = new Dictionary<string, Type> { [Account.CreditAlias] = typeof(Account.Credited) };
        var closed = new Account.Closed(Guid.NewGuid(), DateTimeOffset.UtcNow);
        var credit = new Account.Credited(Amount);
        await using IDocumentStore documents = database.OpenStore();
        var original = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
        var missing = new Stream<Account, Guid>(documents, Account.Category, known);
        _ = await original.Initiate([closed, credit], Guid.NewGuid(), CancellationToken.None);
        var received = new List<Guid>();

        // Act
        DeliveryStatus failed = await missing.Deliver(_all, Receive, CancellationToken.None);
        DeadLetter letter = (await missing.GetDeadLetters(_all, CancellationToken.None)).Single();
        DeliveryStatus advanced = await missing.Deliver(_all, Receive, CancellationToken.None);
        bool requeued = await original.Retry(_all, letter.Position, CancellationToken.None);
        DeliveryStatus restored = await original.Deliver(_all, Receive, CancellationToken.None);
        DeliveryStatus complete = await original.Deliver(_all, Receive, CancellationToken.None);

        // Assert
        _ = await Assert.That(failed).IsEqualTo(DeliveryStatus.DeadLettered);
        _ = await Assert.That(letter.Error).IsEqualTo(typeof(InvalidDataException).FullName);
        _ = await Assert.That(advanced).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(requeued).IsTrue();
        _ = await Assert.That(restored).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(complete).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(received.SequenceEqual([credit.Identity, closed.Identity])).IsTrue();

        Task Receive(Event message, CancellationToken token)
        {
            received.Add(message.Fact.Identity);

            return Task.CompletedTask;
        }
    }
}