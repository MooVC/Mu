namespace Mu.Communications.Ipc.Grpc.ServiceActivatorTests;

using SimpleInjector;

public sealed class WhenCreateIsCalled
{
    [Test]
    public async Task GivenNullServiceProviderThenIdentifiesTheArgument()
    {
        // Arrange
        using var container = new Container();
        var subject = new ServiceActivator<object>(container);
        IServiceProvider serviceProvider = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = subject.Create(serviceProvider));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(serviceProvider));
    }
}