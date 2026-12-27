namespace Mu.Composition.RegistrationFallbacksTests;

using Mu.Auditing;
using SimpleInjector;

public sealed class WhenRegisterIsCalled
{
    [Test]
    [Arguments("container")]
    [Arguments("lifestyle")]
    public async Task GivenMissingDependencyThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        using var available = new Container();
        Container container = missing == nameof(container) ? default! : available;
        Lifestyle lifestyle = missing == nameof(lifestyle) ? default! : Lifestyle.Singleton;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            RegistrationFallbacks.Register<IScopeManager, ScopeManager>(container, lifestyle));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}