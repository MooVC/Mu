namespace Mu.Auditing.Composition;

using Light.GuardClauses;
using Microsoft.Extensions.Configuration;
using Mu.Auditing.Configuration;
using Mu.Configuration;
using SimpleInjector;
using static Mu.Auditing.Composition.ContainerExtensions_Resources;

/// <summary>
/// Registers auditing services and the ambient scope manager with Simple Injector.
/// </summary>
public static partial class ContainerExtensions
{
    extension(Container container)
    {
        /// <summary>
        /// Registers an auditor using the audit options in the configuration.
        /// </summary>
        /// <param name="configuration">The source of audit options.</param>
        /// <returns>The container.</returns>
        public Container RegisterAuditor(IConfiguration configuration)
        {
            _ = container.MustNotBeNull(message: RegisterAuditorContainerRequired);
            _ = configuration.MustNotBeNull(message: RegisterAuditorConfigurationRequired);

            AuditOptions? options = configuration
                .GetSection<AuditOptions>()
                .Get<AuditOptions>();

            return container.RegisterAuditor(options: options);
        }

        /// <summary>
        /// Registers an auditor using the supplied options or the defaults.
        /// </summary>
        /// <param name="options">The audit options.</param>
        /// <returns>The container.</returns>
        public Container RegisterAuditor(AuditOptions? options = default)
        {
            _ = container.MustNotBeNull(message: RegisterAuditorContainerRequired);

            options ??= AuditOptions.Default;

            return options.Type switch
            {
                _ => container.RegisterInMemoryAuditor(),
            };
        }

        private Container RegisterInMemoryAuditor()
        {
            container.RegisterConditional<IAuditor, InMemoryAuditor>(Lifestyle.Singleton, context => !context.Handled);

            return container;
        }
    }
}