namespace Mu.Modelling.Services.GuidAllocatorTests;

using Light.GuardClauses.Exceptions;
using Mu.Testing;

public sealed class WhenConfirmIsCalled
{
    [Test]
    public async Task GivenCanceledTokenThenReportsCancellation()
    {
        // Arrange
        var subject = new GuidAllocator();
        var token = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => subject.Confirm(TestData.Identity, token).AsTask());

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
    }

    [Test]
    public async Task GivenEmptyIdentityThenIdentifiesTheArgument()
    {
        // Arrange
        var subject = new GuidAllocator();
        Guid identity = Guid.Empty;

        // Act
        ArgumentDefaultException? error = await Assert.ThrowsAsync<ArgumentDefaultException>(() => subject.Confirm(identity, CancellationToken.None).AsTask());

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(identity));
    }

    [Test]
    public async Task GivenIdentityThenCompletes()
    {
        // Arrange
        var subject = new GuidAllocator();

        // Act
        ValueTask result = subject.Confirm(TestData.Identity, CancellationToken.None);

        // Assert
        _ = await Assert.That(result.IsCompletedSuccessfully).IsTrue();
        await result;
    }
}