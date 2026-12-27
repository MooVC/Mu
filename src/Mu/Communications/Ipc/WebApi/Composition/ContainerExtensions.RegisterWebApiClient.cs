namespace Mu.Communications.Ipc.WebApi.Composition;

using Ardalis.GuardClauses;
using Microsoft.Extensions.DependencyInjection;
using Mu.Communications.Tracing;
using Mu.Composition;
using Mu.Configuration;
using SimpleInjector;
using static Mu.Communications.Ipc.WebApi.Composition.ContainerExtensions_Resources;

/// <summary>
/// Registers Web API clients and hosted services with the container.
/// </summary>
public static partial class ContainerExtensions
{
    private static readonly object _httpServices = new();

    extension(Container container)
    {
        /// <summary>
        /// Registers a scoped client backed by a named factory-created HTTP client.
        /// </summary>
        /// <typeparam name="TClient">The application client contract.</typeparam>
        /// <param name="options">The remote Web API settings.</param>
        /// <param name="factory">Creates the application client using its HTTP client and scribe.</param>
        /// <returns>The container.</returns>
        public Container RegisterWebApiClient<TClient>(Remote.WebApiOptions options, Func<HttpClient, IScribe, TClient> factory)
            where TClient : class
        {
            _ = Guard.Against.Null(container, message: RegisterWebApiClientContainerRequired);
            _ = Guard.Against.Null(options, message: RegisterWebApiClientOptionsRequired);
            _ = Guard.Against.Null(factory, message: RegisterWebApiClientFactoryRequired);

            Lazy<ServiceProvider> services = container.ContainerScope.GetOrSetItem(
                _httpServices,
                (_, _) => new Lazy<ServiceProvider>(() => CreateWebApiClientServices(container)));

            container.Register(() => CreateWebApiClient(container, factory, options, services), Lifestyle.Scoped);

            return container;
        }
    }

    private static TClient CreateWebApiClient<TClient>(
        Container container,
        Func<HttpClient, IScribe, TClient> factory,
        Remote.WebApiOptions options,
        Lazy<ServiceProvider> services)
        where TClient : class
    {
        IHttpClientFactory clients = GetWebApiClientFactory(container, services);
        HttpClient client = clients.CreateClient(typeof(TClient).FullName!);

        try
        {
            client.BaseAddress = options.Address;
            client.MaxResponseContentBufferSize = options.MaxResponseContentBufferSize;
            client.Timeout = options.Timeout;
            TClient implementation = factory(client, container.GetInstance<IScribe>());
            Lifestyle.Scoped.RegisterForDisposal(container, client);

            return implementation;
        }
        catch
        {
            client.Dispose();

            throw;
        }
    }

    private static ServiceProvider CreateWebApiClientServices(Container container)
    {
        var services = new ServiceCollection();
        _ = services.AddHttpClient();
        ServiceProvider provider = services.BuildServiceProvider();

        try
        {
            container.ContainerScope.RegisterForDisposal(provider);

            return provider;
        }
        catch
        {
            provider.Dispose();

            throw;
        }
    }

    private static IHttpClientFactory GetWebApiClientFactory(Container container, Lazy<ServiceProvider> services)
    {
        if (container.GetCurrentRegistrations().Any(registration => registration.ServiceType == typeof(IHttpClientFactory)))
        {
            return container.GetInstance<IHttpClientFactory>();
        }

        IServiceProvider provider = (container.ContainerScope.GetItem(typeof(CompositionContext)) as CompositionContext)?.ServiceProvider
            ?? services.Value;

        return provider.GetRequiredService<IHttpClientFactory>();
    }
}