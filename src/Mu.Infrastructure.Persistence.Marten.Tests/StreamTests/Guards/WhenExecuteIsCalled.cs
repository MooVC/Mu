namespace Mu.Infrastructure.Persistence.Marten.StreamTests.Guards;

using global::Marten;
using Mu.Persistence;

public sealed class WhenExecuteIsCalled
{
    [Test]
    [Arguments("request")]
    [Arguments("execute")]
    public async Task GivenMissingArgumentThenIdentifiesItBeforeAccessingStorage(string missing)
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents);
        IdempotencyRequest request = missing == nameof(request) ? default! : new(Guid.NewGuid(), "open", "caller", "fingerprint");
        Func<CancellationToken, Task<Result<int>>> execute = missing == nameof(execute) ? default! : _ => throw new InvalidOperationException();

        string expected = missing == nameof(request)
            ? Stream_Resources.ExecuteRequestRequired
            : Stream_Resources.ExecuteCallbackRequired;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            subject.Execute(request, execute, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error!.Message).StartsWith(expected);
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task GivenCanceledTokenThenCancelsBeforeAccessingStorageOrInvokingTheCallback()
    {
        // Arrange
        Stream<Account, Guid> subject = TestStream.Create(out IDocumentStore documents);
        var request = new IdempotencyRequest(Guid.NewGuid(), "open", "caller", "fingerprint");
        var token = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            subject.Execute<int>(request, _ => throw new InvalidOperationException(), token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
        _ = await Assert.That(documents.ReceivedCalls()).IsEmpty();
    }
}