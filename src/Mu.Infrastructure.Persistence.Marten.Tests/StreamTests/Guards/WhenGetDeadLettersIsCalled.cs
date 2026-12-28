namespace Mu.Infrastructure.Persistence.Marten.StreamTests.Guards;

using global::Marten;
using Mu.Communications.PubSub;

public sealed class WhenGetDeadLettersIsCalled
{
    [Test]
    public async Task GivenAMissingSubscriptionThenIdentifiesItBeforeAccessingStorage()
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents);
        Subscription subscription = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            subject.GetDeadLetters(subscription, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(subscription));
        _ = await Assert.That(error!.Message).StartsWith(Stream_Resources.DeliverSubscriptionRequired);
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
            subject.GetDeadLetters(subscription, token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }
}