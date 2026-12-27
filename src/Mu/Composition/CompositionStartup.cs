namespace Mu.Composition;

using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

/// <summary>
/// Configures Kestrel listeners and performs deferred container verification before the host starts.
/// </summary>
/// <param name="configuration">The listener settings collected during feature registration.</param>
/// <param name="services">The service provider for the application.</param>
internal sealed class CompositionStartup(IpcHostConfiguration configuration, IServiceProvider services)
    : IHostedLifecycleService
{
    private const int DefaultPort = 50051;

    /// <summary>
    /// Registers the startup service once and obtains the shared listener settings.
    /// </summary>
    /// <param name="services">The application's service collection.</param>
    /// <returns>The listener settings that subsequent feature registrations can extend.</returns>
    public static IpcHostConfiguration Configure(IServiceCollection services)
    {
        IpcHostConfiguration? configuration = services
            .Select(service => service.ImplementationInstance)
            .OfType<IpcHostConfiguration>()
            .FirstOrDefault();

        if (configuration is null)
        {
            configuration = new IpcHostConfiguration();
            _ = services.AddSingleton(configuration);
        }

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, CompositionStartup>());

        return configuration;
    }

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StartedAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StartingAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (configuration.GrpcPorts.Count > 0 || configuration.WebApiPorts.Count > 0 || configuration.UseDefaultPort)
        {
            KestrelServerOptions options = services.GetRequiredService<IOptions<KestrelServerOptions>>().Value;
            IEnumerable<int> ports = configuration.GrpcPorts.Concat(configuration.WebApiPorts).Distinct();

            if (configuration.GrpcPorts.Count == 0 && configuration.WebApiPorts.Count == 0)
            {
                ports = [DefaultPort];
            }

            foreach (int port in ports)
            {
                HttpProtocols protocols = GetProtocols(configuration, port);
                options.ListenAnyIP(port, listener => listener.Protocols = protocols);
            }
        }

        if (services.GetService<CompositionContext>() is { VerifyOnStartup: true } composition)
        {
            composition.Container.Verify();
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StoppedAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StoppingAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private static HttpProtocols GetProtocols(IpcHostConfiguration configuration, int port)
    {
        if (configuration.WebApiPorts.Contains(port))
        {
            return configuration.GrpcPorts.Contains(port)
                ? HttpProtocols.Http1AndHttp2
                : HttpProtocols.Http1;
        }

        return HttpProtocols.Http2;
    }
}