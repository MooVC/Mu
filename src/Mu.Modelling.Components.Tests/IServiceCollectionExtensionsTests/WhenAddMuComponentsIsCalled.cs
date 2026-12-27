namespace Mu.Modelling.Components.IServiceCollectionExtensionsTests;

using Microsoft.Extensions.DependencyInjection;

public sealed class WhenAddMuComponentsIsCalled
{
    [Test]
    public async Task GivenNullServicesThenThrowsArgumentNullException()
    {
        // Arrange
        IServiceCollection services = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => services.AddMuComponents());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(services));
    }
}