namespace Mu.Modelling.Components.MirrorTests;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenNullClientFactoryThenRejectsItAtConstruction()
    {
        // Arrange
        IHttpClientFactory factory = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new Mirror(factory));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(factory));
    }
}