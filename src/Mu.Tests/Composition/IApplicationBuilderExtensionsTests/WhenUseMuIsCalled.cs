namespace Mu.Composition.IApplicationBuilderExtensionsTests;

using Microsoft.AspNetCore.Builder;
using SimpleInjector;

public sealed class WhenUseMuIsCalled
{
    [Test]
    [Arguments("host")]
    [Arguments("container")]
    public async Task GivenMissingDependencyThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        using var available = new Container();
        IApplicationBuilder host = missing == nameof(host) ? default! : Substitute.For<IApplicationBuilder>();
        Container container = missing == nameof(container) ? default! : available;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => host.UseMu(container));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}