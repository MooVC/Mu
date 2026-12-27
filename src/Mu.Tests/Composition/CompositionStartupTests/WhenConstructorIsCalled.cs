namespace Mu.Composition.CompositionStartupTests;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("configuration")]
    [Arguments("services")]
    public async Task GivenMissingDependencyThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        IpcHostConfiguration configuration = missing == nameof(configuration) ? default! : new();
        IServiceProvider services = missing == nameof(services) ? default! : Substitute.For<IServiceProvider>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = new CompositionStartup(configuration, services));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}