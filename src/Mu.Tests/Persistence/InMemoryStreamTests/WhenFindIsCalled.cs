namespace Mu.Persistence.InMemoryStreamTests;

public sealed class WhenFindIsCalled
{
    [Test]
    public async Task GivenNullOptionsThenIdentifiesTheArgument()
    {
        // Arrange
        var subject = new InMemoryStream<Guid>();
        IStream<Guid>.FindOptions options = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => subject.Find(options, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(options));
    }

    [Test]
    public async Task GivenCanceledTokenThenCancelsTheRead()
    {
        // Arrange
        var subject = new InMemoryStream<Guid>();
        var token = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => subject.Find(new(), token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
    }
}