namespace Mu.Composition;

using Light.GuardClauses;
using Microsoft.Extensions.DependencyInjection;
using SimpleInjector;
using SimpleInjector.Integration.ServiceCollection;
using static Mu.Composition.CompositionContext_Resources;

/// <summary>
/// Shares the Mu container and its integration settings between registration and host startup.
/// </summary>
/// <param name="container">The container associated with the host.</param>
internal sealed class CompositionContext(Container container)
{
    /// <summary>
    /// Gets the application container.
    /// </summary>
    /// <value>The Simple Injector container used by Mu.</value>
    public Container Container { get; } = container.MustNotBeNull(message: ConstructorContainerRequired);

    /// <summary>
    /// Gets or sets the registration options for Simple Injector.
    /// </summary>
    /// <value>The integration options captured while adding services, if available.</value>
    public SimpleInjectorAddOptions? IntegrationOptions { get; set; }

    /// <summary>
    /// Gets or sets the service provider for the built application.
    /// </summary>
    /// <value>The host service provider once middleware has been configured.</value>
    public IServiceProvider? ServiceProvider { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to verify registrations during host startup.
    /// </summary>
    /// <value><see langword="true"/> to defer verification until the host starts.</value>
    public bool VerifyOnStartup { get; set; }

    /// <summary>
    /// Finds the composition context registered as an instance in the service collection.
    /// </summary>
    /// <param name="services">The application service registrations.</param>
    /// <returns>The first registered context, or <see langword="null"/> if Mu has not been added.</returns>
    public static CompositionContext? Find(IServiceCollection services)
    {
        _ = services.MustNotBeNull(message: FindServicesRequired);

        return services
            .Select(service => service.ImplementationInstance)
            .OfType<CompositionContext>()
            .FirstOrDefault();
    }
}