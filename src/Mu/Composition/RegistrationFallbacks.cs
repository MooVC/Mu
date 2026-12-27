namespace Mu.Composition;

using Light.GuardClauses;
using SimpleInjector;
using static Mu.Composition.RegistrationFallbacks_Resources;

/// <summary>
/// Supplies default implementations for services that have no explicit registration.
/// </summary>
internal static class RegistrationFallbacks
{
    private static readonly object _registrations = new();

    /// <summary>
    /// Installs a single fallback per container and service type, creating the registration on first use.
    /// </summary>
    /// <typeparam name="TService">The service to resolve.</typeparam>
    /// <typeparam name="TImplementation">The default implementation of the service.</typeparam>
    /// <param name="container">The container that owns the registration.</param>
    /// <param name="lifestyle">The lifetime of instances returned by the fallback.</param>
    /// <returns>The supplied container.</returns>
    public static Container Register<TService, TImplementation>(Container container, Lifestyle lifestyle)
        where TService : class
        where TImplementation : class, TService
    {
        _ = container.MustNotBeNull(message: RegisterContainerRequired);
        _ = lifestyle.MustNotBeNull(message: RegisterLifestyleRequired);

        HashSet<Type> registrations = container.ContainerScope.GetOrSetItem(_registrations, static (_, _) => new HashSet<Type>());

        if (!registrations.Contains(typeof(TService)))
        {
            var registration = new Lazy<Registration>(() => lifestyle.CreateRegistration<TImplementation>(container));

            container.ResolveUnregisteredType += (_, arguments) =>
            {
                if (!arguments.Handled && arguments.UnregisteredServiceType == typeof(TService))
                {
                    arguments.Register(registration.Value);
                }
            };

            _ = registrations.Add(typeof(TService));
        }

        return container;
    }
}