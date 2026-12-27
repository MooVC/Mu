namespace Mu.Composition.CompositionStartupTests;

using Microsoft.Extensions.DependencyInjection;

public sealed class WhenConfigureIsCalled
{
    [Test]
    public async Task GivenNullServicesThenIdentifiesTheArgument()
    {
        // Arrange
        IServiceCollection services = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => CompositionStartup.Configure(services));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(services));
    }
}