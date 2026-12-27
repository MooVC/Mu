namespace Mu.Composition.CompositionContextTests;

using SimpleInjector;

public sealed class WhenConstructorIsCalled
{
    [Test]
    public async Task GivenNullContainerThenIdentifiesTheArgument()
    {
        // Arrange
        Container container = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new CompositionContext(container));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(container));
    }
}