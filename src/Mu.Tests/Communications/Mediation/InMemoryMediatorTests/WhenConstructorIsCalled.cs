namespace Mu.Communications.Mediation.InMemoryMediatorTests;

using Microsoft.Extensions.Logging;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("logger")]
    [Arguments("provider")]
    public async Task GivenMissingDependencyThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        ILogger<InMemoryMediator> logger = missing == nameof(logger) ? default! : Substitute.For<ILogger<InMemoryMediator>>();
        IServiceProvider provider = missing == nameof(provider) ? default! : Substitute.For<IServiceProvider>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new InMemoryMediator(logger, provider));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}