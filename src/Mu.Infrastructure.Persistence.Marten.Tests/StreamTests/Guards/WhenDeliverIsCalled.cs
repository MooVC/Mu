namespace Mu.Infrastructure.Persistence.Marten.StreamTests.Guards;

using global::Marten;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;

public sealed class WhenDeliverIsCalled
{
    [Test]
    [Arguments("subscription")]
    [Arguments("deliver")]
    public async Task GivenMissingInputThenIdentifiesItBeforeAccessingStorage(string missing)
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents);
        Subscription subscription = missing == nameof(subscription) ? default! : new("balance", typeof(Account.Credited));
        Func<Event, CancellationToken, Task> deliver = missing == nameof(deliver) ? default! : (_, _) => Task.CompletedTask;

        string expected = missing == nameof(subscription)
            ? Stream_Resources.DeliverSubscriptionRequired
            : Stream_Resources.DeliverCallbackRequired;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            subject.Deliver(subscription, deliver, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error!.Message).StartsWith(expected);
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task GivenUnregisteredFactThenIdentifiesTheSubscriptionBeforeAccessingStorage()
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents);
        var subscription = new Subscription("unregistered", typeof(Account.Incompatible));

        // Act
        ArgumentException? error = await Assert.ThrowsAsync<ArgumentException>(() =>
            subject.Deliver(subscription, (_, _) => Task.CompletedTask, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(subscription));
        _ = await Assert.That(error!.Message).Contains(nameof(Account.Incompatible));
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task GivenCanceledTokenThenCancelsBeforeAccessingStorage()
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents);
        var subscription = new Subscription("balance", typeof(Account.Credited));
        var token = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            subject.Deliver(subscription, (_, _) => Task.CompletedTask, token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }
}