namespace Mu.Composition.WebApplicationBuilderExtensionsTests;

using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;

public sealed class WhenConfigureMuIsCalled
{
    private const int DefaultPort = 50051;

    private const int DynamicPort = 0;

    [Test]
    public async Task GivenNullBuilderThenIdentifiesTheArgument()
    {
        // Arrange
        WebApplicationBuilder builder = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => builder.ConfigureMu());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(builder));
    }

    [Test]
    public async Task GivenNoMuServicesThenTheDefaultListenerIsStarted()
    {
        // Arrange
        int? requestedPort = null;
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        _ = builder.ConfigureMu();

        // Observe Mu's default before letting the OS allocate a port for this test host.
        _ = builder.Services.Configure<KestrelServerOptions>(options => options.ConfigureEndpointDefaults(listener =>
        {
            IPEndPoint endpoint = listener.IPEndPoint!;
            requestedPort = endpoint.Port;
            endpoint.Port = DynamicPort;
        }));

        await using WebApplication host = builder.Build();

        // Act
        await host.StartAsync();
        IServer server = host.Services.GetRequiredService<IServer>();
        ICollection<string> addresses = server.Features.Get<IServerAddressesFeature>()!.Addresses;

        // Assert
        _ = await Assert.That(requestedPort).IsEqualTo(DefaultPort);
        string address = await Assert.That(addresses).HasSingleItem();
        _ = await Assert.That(new Uri(address).Port).IsGreaterThan(DynamicPort);
    }

    [Test]
    public async Task GivenAnExplicitListenerAfterDefaultConfigurationThenOnlyTheExplicitListenerIsStarted()
    {
        // Arrange
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        _ = builder.ConfigureMu();
        _ = builder.ConfigureMu(options => options.ListenAnyIP(DynamicPort, listener => listener.Protocols = HttpProtocols.Http2));
        await using WebApplication host = builder.Build();

        // Act
        await host.StartAsync();
        IServer server = host.Services.GetRequiredService<IServer>();
        ICollection<string> addresses = server.Features.Get<IServerAddressesFeature>()!.Addresses;

        // Assert
        string address = await Assert.That(addresses).HasSingleItem();
        _ = await Assert.That(new Uri(address).Port).IsGreaterThan(DynamicPort);
    }
}