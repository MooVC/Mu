namespace Mu.Composition;

using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

internal sealed class CompositionStartup(IpcHostConfiguration configuration, IServiceProvider services)
    : IHostedLifecycleService
{
    private const int DefaultPort = 50051;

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

    public Task StartAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task StartedAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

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

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task StoppedAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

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