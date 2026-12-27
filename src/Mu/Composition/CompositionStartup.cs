namespace Mu.Composition;

using Light.GuardClauses;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using static Mu.Composition.CompositionStartup_Resources;

/// <summary>
/// Configures Kestrel listeners and performs deferred container verification before the host starts.
/// </summary>
/// <param name="configuration">The listener settings collected during feature registration.</param>
/// <param name="services">The service provider for the application.</param>
internal sealed class CompositionStartup(IpcHostConfiguration configuration, IServiceProvider services)
    : IHostedLifecycleService
{
    private const int DefaultPort = 50051;

    private readonly IpcHostConfiguration _configuration = configuration.MustNotBeNull(message: ConstructorConfigurationRequired);
    private readonly IServiceProvider _services = services.MustNotBeNull(message: ConstructorServicesRequired);

    /// <summary>
    /// Registers the startup service once and obtains the shared listener settings.
    /// </summary>
    /// <param name="services">The application's service collection.</param>
    /// <returns>The listener settings that subsequent feature registrations can extend.</returns>
    public static IpcHostConfiguration Configure(IServiceCollection services)
    {
        _ = services.MustNotBeNull(message: ConfigureServicesRequired);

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
        return Complete(cancellationToken);
    }

    /// <inheritdoc />
    public Task StartedAsync(CancellationToken cancellationToken)
    {
        return Complete(cancellationToken);
    }

    /// <inheritdoc />
    public Task StartingAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_configuration.GrpcPorts.Count > 0 || _configuration.WebApiPorts.Count > 0 || _configuration.UseDefaultPort)
        {
            KestrelServerOptions options = _services.GetRequiredService<IOptions<KestrelServerOptions>>().Value;
            IEnumerable<int> ports = _configuration.GrpcPorts.Concat(_configuration.WebApiPorts).Distinct();

            if (_configuration.GrpcPorts.Count == 0 && _configuration.WebApiPorts.Count == 0)
            {
                ports = [DefaultPort];
            }

            foreach (int port in ports)
            {
                HttpProtocols protocols = GetProtocols(_configuration, port);
                options.ListenAnyIP(port, listener => listener.Protocols = protocols);
            }
        }

        if (_services.GetService<CompositionContext>() is { VerifyOnStartup: true } composition)
        {
            composition.Container.Verify();
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Complete(cancellationToken);
    }

    /// <inheritdoc />
    public Task StoppedAsync(CancellationToken cancellationToken)
    {
        return Complete(cancellationToken);
    }

    /// <inheritdoc />
    public Task StoppingAsync(CancellationToken cancellationToken)
    {
        return Complete(cancellationToken);
    }

    private static Task Complete(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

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