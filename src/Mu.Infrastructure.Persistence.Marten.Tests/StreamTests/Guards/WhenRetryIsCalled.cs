namespace Mu.Infrastructure.Persistence.Marten.StreamTests.Guards;

using global::Marten;
using Mu.Communications.PubSub;

public sealed class WhenRetryIsCalled
{
    [Test]
    public async Task GivenAMissingSubscriptionThenIdentifiesItBeforeAccessingStorage()
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents);
        Subscription subscription = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            subject.Retry(subscription, 1, CancellationToken.None));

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
            subject.Retry(subscription, 1, token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }

    [Test]
    [Arguments(0L)]
    [Arguments(-1L)]
    public async Task GivenANonPositivePositionThenIdentifiesThePosition(long position)
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents);
        var subscription = new Subscription("balance", typeof(Account.Credited));

        // Act
        ArgumentOutOfRangeException? error = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            subject.Retry(subscription, position, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(position));
        _ = await Assert.That(error!.Message).StartsWith(Stream_Resources.RetryPositionRequired);
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }
}