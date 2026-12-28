namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using System.Collections.Immutable;
using global::Marten;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;
using Mu.Modelling.State;
using Mu.Persistence;

public sealed partial class WhenDeliverIsCalled
{
    [Test]
    public async Task GivenAFailedPolicyThenRollsBackItsWritesAndNestedMutationUntilTheRetrySucceeds()
    {
        // Arrange
        var closures = new Subscription(Consumer, typeof(Account.Closed));
        var published = new List<Event>();
        var source = Guid.NewGuid();
        var target = Guid.NewGuid();
        var request = new IdempotencyRequest(Guid.NewGuid(), "close", Consumer, "original");
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
        _ = await subject.Initiate([new Account.Credited(Amount)], source, CancellationToken.None);
        int calls = 0;

        // Act
        DeliveryStatus failed = await subject.Deliver(_credits, Apply, CancellationToken.None);
        ImmutableArray<Event> rolledBack = await subject.Find(new(Identity: target), CancellationToken.None);
        DeliveryStatus unpublished = await subject.Deliver(closures, Receive, CancellationToken.None);
        DeliveryStatus retried = await subject.Deliver(_credits, Apply, CancellationToken.None);
        Result<Guid> replay = await subject.Execute<Guid>(request, _ => throw new InvalidOperationException(), CancellationToken.None);
        DeliveryStatus completed = await subject.Deliver(_credits, Apply, CancellationToken.None);
        ImmutableArray<Event> committed = await subject.Find(new(Identity: target), CancellationToken.None);
        DeliveryStatus initiated = await subject.Deliver(closures, Receive, CancellationToken.None);
        DeliveryStatus appended = await subject.Deliver(closures, Receive, CancellationToken.None);
        DeliveryStatus exhausted = await subject.Deliver(closures, Receive, CancellationToken.None);

        // Assert
        _ = await Assert.That(failed).IsEqualTo(DeliveryStatus.Retrying);
        _ = await Assert.That(rolledBack).IsEmpty();
        _ = await Assert.That(unpublished).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(retried).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(replay.Value).IsEqualTo(target);
        _ = await Assert.That(completed).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(calls).IsEqualTo(2);
        _ = await Assert.That(committed.Length).IsEqualTo(2);
        _ = await Assert.That(initiated).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(appended).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(exhausted).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(published.SequenceEqual(committed)).IsTrue();

        Task Receive(Event message, CancellationToken token)
        {
            published.Add(message);

            return Task.CompletedTask;
        }

        async Task Apply(Event message, CancellationToken token)
        {
            _ = await subject.Execute(request, Close, token);
            Event saved = (await subject.Find(new(Identity: target), token)).Single();
            Reference<Guid> origin = ((Event<Account.Closed, Guid>)saved).Origin;
            var expected = new Revision(saved.CommittedAt, origin.Revision);
            _ = await subject.Append([new Account.Closed(Guid.NewGuid(), message.CommittedAt)], target, expected, token);

            if (calls == 1)
            {
                throw new InvalidOperationException();
            }
        }

        async Task<Result<Guid>> Close(CancellationToken token)
        {
            calls++;
            _ = await subject.Initiate([new Account.Closed(Guid.NewGuid(), DateTimeOffset.UtcNow)], target, token);

            return target;
        }
    }

    [Test]
    public async Task GivenCancellationAfterWritingThenRollsBackAndDoesNotConsumeAnAttempt()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var subscription = new Subscription(Consumer, typeof(Account.Credited), maxAttempts: 1);
        var target = Guid.NewGuid();
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
        _ = await subject.Initiate([new Account.Credited(Amount)], Guid.NewGuid(), CancellationToken.None);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            subject.Deliver(subscription, Cancel, source.Token));

        ImmutableArray<Event> history = await subject.Find(new(Identity: target), CancellationToken.None);
        DeliveryStatus retried = await subject.Deliver(subscription, (_, _) => Task.CompletedTask, CancellationToken.None);

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(source.Token);
        _ = await Assert.That(history).IsEmpty();
        _ = await Assert.That(retried).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(await subject.GetDeadLetters(subscription, CancellationToken.None)).IsEmpty();

        async Task Cancel(Event message, CancellationToken token)
        {
            _ = await subject.Initiate([new Account.Closed(Guid.NewGuid(), message.CommittedAt)], target, token);
            await source.CancelAsync();
        }
    }

    [Test]
    public async Task GivenAPolicyHandlesANestedRequestFailureThenOnlyTheChildWritesRollBack()
    {
        // Arrange
        var request = new IdempotencyRequest(Guid.NewGuid(), "close", Consumer, "original");
        var target = Guid.NewGuid();
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
        _ = await subject.Initiate([new Account.Credited(Amount)], Guid.NewGuid(), CancellationToken.None);

        // Act
        DeliveryStatus result = await subject.Deliver(_credits, Handle, CancellationToken.None);
        ImmutableArray<Event> history = await subject.Find(new(Identity: target), CancellationToken.None);

        // Assert
        _ = await Assert.That(result).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(history).IsEmpty();

        async Task Handle(Event message, CancellationToken token)
        {
            try
            {
                _ = await subject.Execute<Guid>(
                    request,
                    async cancellation =>
                    {
                        _ = await subject.Initiate([new Account.Closed(Guid.NewGuid(), message.CommittedAt)], target, cancellation);

                        throw new InvalidOperationException();
                    },
                    token);
            }
            catch (InvalidOperationException)
            {
                // The policy handles the failed child request without failing the delivery.
            }
        }
    }
}