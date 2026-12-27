namespace Mu.Infrastructure.Persistence.Marten.StreamTests.Guards;

using System.Collections.Immutable;
using global::Marten;
using Mu.Communications.Messaging;
using Mu.Persistence;

public sealed class WhenFindIsCalled
{
    [Test]
    public async Task GivenNullOptionsThenIdentifiesTheArgumentBeforeOpeningASession()
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents);
        IStream<Guid>.FindOptions options = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => subject.Find(options, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(options));
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task GivenCanceledTokenThenCancelsBeforeOpeningASession()
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents);
        var token = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => subject.Find(new(), token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task GivenFirstRevisionBeyondTheDatabaseLimitThenReturnsNoEventsWithoutOpeningASession()
    {
        // Arrange
        const ulong first = (ulong)long.MaxValue + 1;
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents);
        var options = new IStream<Guid>.FindOptions(Revision: (first, ulong.MaxValue));

        // Act
        ImmutableArray<Event> events = await subject.Find(options, CancellationToken.None);

        // Assert
        _ = await Assert.That(events).IsEmpty();
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }
}