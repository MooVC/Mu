namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using global::Marten;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;
using Mu.Persistence;

public sealed partial class WhenDeliverIsCalled
{
    [Test]
    public async Task GivenAConcurrentHostThenSkipsOnlyTheBusySubscription()
    {
        // Arrange
        var independent = new Subscription("independent", typeof(Account.Credited));
        string schema = PostgreSqlDatabase.NewSchema();
        await using IDocumentStore first = database.OpenStore(schema);
        await using IDocumentStore second = database.OpenStore(schema);
        var owner = new Stream<Account, Guid>(first, Account.Category, Account.FactTypes);
        var contender = new Stream<Account, Guid>(second, Account.Category, Account.FactTypes);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        _ = await owner.Initiate([new Account.Credited(Amount)], Guid.NewGuid(), timeout.Token);

        // Act
        Task<DeliveryStatus> work = owner.Deliver(_credits, Hold, timeout.Token);
        await entered.Task.WaitAsync(timeout.Token);
        DeliveryStatus busy;
        DeliveryStatus separate;

        try
        {
            busy = await contender.Deliver(_credits, (_, _) => throw new InvalidOperationException(), timeout.Token);
            separate = await contender.Deliver(independent, (_, _) => Task.CompletedTask, timeout.Token);
        }
        finally
        {
            release.SetResult();
        }

        DeliveryStatus completed = await work;
        DeliveryStatus rechecked = await contender.Deliver(_credits, (_, _) => throw new InvalidOperationException(), timeout.Token);

        // Assert
        _ = await Assert.That(busy).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(separate).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(completed).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(rechecked).IsEqualTo(DeliveryStatus.Idle);

        async Task Hold(Event message, CancellationToken token)
        {
            entered.SetResult();
            await release.Task.WaitAsync(token);
        }
    }

    [Test]
    public async Task GivenALowerSequenceCommittedLateThenDeliversItDespiteAnAcknowledgedHigherSequence()
    {
        // Arrange
        string schema = PostgreSqlDatabase.NewSchema();
        await using IDocumentStore first = database.OpenStore(schema);
        await using IDocumentStore second = database.OpenStore(schema);
        var writer = new Stream<Account, Guid>(first, Account.Category, Account.FactTypes);
        var reader = new Stream<Account, Guid>(second, Account.Category, Account.FactTypes);
        var request = new IdempotencyRequest(Guid.NewGuid(), "credit", Consumer, "original");
        var lower = new Account.Credited(Amount);
        var higher = new Account.Credited(Amount * 2);
        var received = new List<Guid>();
        var written = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        // Act
        Task<Result<Guid>> pending = writer.Execute(request, WriteAndHold, timeout.Token);
        await written.Task.WaitAsync(timeout.Token);
        DeliveryStatus early;

        try
        {
            _ = await reader.Initiate([higher], Guid.NewGuid(), timeout.Token);
            early = await reader.Deliver(_credits, Receive, timeout.Token);
        }
        finally
        {
            release.SetResult();
        }

        _ = await pending;
        DeliveryStatus late = await reader.Deliver(_credits, Receive, timeout.Token);
        DeliveryStatus complete = await reader.Deliver(_credits, Receive, timeout.Token);

        // Assert
        _ = await Assert.That(early).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(late).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(complete).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(received.SequenceEqual([higher.Identity, lower.Identity])).IsTrue();

        Task Receive(Event message, CancellationToken token)
        {
            received.Add(message.Fact.Identity);

            return Task.CompletedTask;
        }

        async Task<Result<Guid>> WriteAndHold(CancellationToken token)
        {
            _ = await writer.Initiate([lower], Guid.NewGuid(), token);
            written.SetResult();
            await release.Task.WaitAsync(token);

            return lower.Identity;
        }
    }
}