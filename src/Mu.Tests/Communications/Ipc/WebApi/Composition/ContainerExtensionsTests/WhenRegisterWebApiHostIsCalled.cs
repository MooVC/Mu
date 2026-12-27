namespace Mu.Communications.Ipc.WebApi.Composition.ContainerExtensionsTests;

using System.Net;
using Microsoft.Extensions.Options;
using Mu.Configuration;
using SimpleInjector;

public sealed class WhenRegisterWebApiHostIsCalled
{
    [Test]
    [Arguments(IPEndPoint.MinPort - 1)]
    [Arguments(IPEndPoint.MaxPort + 1)]
    public async Task GivenInvalidPortThenIdentifiesTheArgument(int port)
    {
        // Arrange
        using var container = new Container();
        var options = new Hosted.WebApiOptions { Port = port };

        // Act
        ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(() => _ = container.RegisterWebApiHost<Service>(options));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo($"{nameof(options)}.{nameof(options.Port)}");
    }

    [Test]
    public async Task GivenNegativeBodySizeThenIdentifiesTheArgument()
    {
        // Arrange
        using var container = new Container();
        var options = new Hosted.WebApiOptions { MaxRequestBodySize = -1 };

        // Act
        ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(() => _ = container.RegisterWebApiHost<Service>(options));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(options));
    }

    [Test]
    public async Task GivenHostedSettingsThenSettingsAreStoredForTheService()
    {
        // Arrange
        const long maximumBodySize = 1024;
        using var container = new Container();
        var options = new Hosted.WebApiOptions { MaxRequestBodySize = maximumBodySize };

        // Act
        Container actual = container.RegisterWebApiHost<Service>(options);
        WebApiServiceOptions<Service> stored = container.GetInstance<IOptions<WebApiServiceOptions<Service>>>().Value;

        // Assert
        _ = await Assert.That(actual).IsSameReferenceAs(container);
        _ = await Assert.That(stored.MaxRequestBodySize).IsEqualTo(options.MaxRequestBodySize);
    }

    [Test]
    [Arguments(0, "container")]
    [Arguments(1, "options")]
    public async Task GivenNullArgumentThenThrowsArgumentNullException(int argument, string parameter)
    {
        // Arrange
        using var container = new Container();
        Container subject = argument == 0 ? default! : container;
        Hosted.WebApiOptions options = argument == 1 ? default! : new();

        // Act
        Exception? exception = Capture(() => _ = subject.RegisterWebApiHost<Service>(options));

        // Assert
        _ = await Assert.That(exception).IsTypeOf<ArgumentNullException>();
        _ = await Assert.That(((ArgumentNullException)exception!).ParamName).IsEqualTo(parameter);
    }

    private static Exception? Capture(Action action)
    {
        try
        {
            action();

            return default;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    public sealed class Service
    {
        public string Name { get; } = nameof(Service);
    }
}