namespace Mu.Persistence.InMemoryStreamTests;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenNullSemaphoreThenIdentifiesTheArgument()
    {
        // Arrange
        SemaphoreSlim semaphore = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new InMemoryStream<Guid>(semaphore));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(semaphore));
    }
}