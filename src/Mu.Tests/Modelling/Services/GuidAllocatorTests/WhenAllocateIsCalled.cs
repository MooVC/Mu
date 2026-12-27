namespace Mu.Modelling.Services.GuidAllocatorTests;

using Mu.Testing;

public sealed class WhenAllocateIsCalled
{
    [Test]
    public async Task GivenNullUseCaseThenIdentifiesTheArgument()
    {
        // Arrange
        var subject = new GuidAllocator();
        TestData.TestMutation useCase = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => subject.Allocate(useCase, CancellationToken.None).AsTask());

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(useCase));
    }

    [Test]
    public async Task GivenCanceledTokenThenReportsCancellation()
    {
        // Arrange
        var subject = new GuidAllocator();
        var token = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            subject.Allocate(new TestData.TestMutation(), token).AsTask());

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
    }

    [Test]
    public async Task GivenUseCaseThenReturnsVersionSevenGuidForProposedTime()
    {
        // Arrange
        var useCase = new TestData.TestMutation(TestData.Identity, TestData.ProposedAt);
        var subject = new GuidAllocator();

        // Act
        Guid result = await subject.Allocate(useCase, CancellationToken.None);

        // Assert
        _ = await Assert.That(result.ToString("N")[12]).IsEqualTo('7');
    }
}