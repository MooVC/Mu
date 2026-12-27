namespace Mu.Communications.Mediation.Composition;

using Ardalis.GuardClauses;
using Microsoft.Extensions.Configuration;
using Mu.Communications.Mediation.Configuration;
using Mu.Configuration;
using SimpleInjector;
using static Mu.Communications.Mediation.Composition.ContainerExtensions_Resources;

/// <summary>
/// Registers use case mediation with the container.
/// </summary>
public static partial class ContainerExtensions
{
    extension(Container container)
    {
        /// <summary>
        /// Registers a mediator using the mediation options in the configuration.
        /// </summary>
        /// <param name="configuration">The source of mediation options.</param>
        /// <returns>The container.</returns>
        public Container RegisterMediator(IConfiguration configuration)
        {
            _ = Guard.Against.Null(container, message: RegisterMediatorContainerRequired);
            _ = Guard.Against.Null(configuration, message: RegisterMediatorConfigurationRequired);

            MediationOptions? options = configuration
                .GetSection<MediationOptions>()
                .Get<MediationOptions>();

            return container.RegisterMediator(options: options);
        }

        /// <summary>
        /// Registers a mediator using the supplied options or the defaults.
        /// </summary>
        /// <param name="options">The mediation options.</param>
        /// <returns>The container.</returns>
        public Container RegisterMediator(MediationOptions? options = default)
        {
            _ = Guard.Against.Null(container, message: RegisterMediatorContainerRequired);

            options ??= MediationOptions.Default;

            return options.Type switch
            {
                _ => container.RegisterInMemoryMediator(),
            };
        }

        private Container RegisterInMemoryMediator()
        {
            container.RegisterConditional<IMediator, InMemoryMediator>(Lifestyle.Scoped, context => !context.Handled);

            return container;
        }
    }
}