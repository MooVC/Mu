namespace Mu.Composition.CompositionContextTests;

using Microsoft.Extensions.DependencyInjection;

public sealed class WhenFindIsCalled
{
    [Test]
    public async Task GivenNullServicesThenIdentifiesTheArgument()
    {
        // Arrange
        IServiceCollection services = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => CompositionContext.Find(services));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(services));
    }
}