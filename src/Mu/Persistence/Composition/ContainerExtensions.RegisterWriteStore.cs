namespace Mu.Persistence.Composition;

using Light.GuardClauses;
using Microsoft.Extensions.Configuration;
using Mu.Communications.PubSub;
using Mu.Composition;
using Mu.Configuration;
using Mu.Modelling.Services;
using Mu.Modelling.State;
using Mu.Persistence.Configuration;
using SimpleInjector;
using static Mu.Persistence.Composition.ContainerExtensions_Resources;

/// <summary>
/// Registers aggregate write stores and their event streams with Simple Injector.
/// </summary>
public static partial class ContainerExtensions
{
    extension(Container container)
    {
        /// <summary>
        /// Configures persistence for an aggregate using the <c>WriteStore</c> configuration section.
        /// </summary>
        /// <typeparam name="TAggregate">The aggregate whose history the store manages.</typeparam>
        /// <typeparam name="TIdentity">The type of the aggregate identifier.</typeparam>
        /// <param name="configuration">The configuration from which to read the provider selection.</param>
        /// <returns>The container with the registrations applied.</returns>
        /// <remarks>External providers must register their own stream or write store. The in-memory fallback is available only for the in-memory selection.</remarks>
        public Container RegisterWriteStore<TAggregate, TIdentity>(IConfiguration configuration)
            where TAggregate : Aggregate, new()
            where TIdentity : struct
        {
            _ = container.MustNotBeNull(message: RegisterWriteStoreContainerRequired);
            _ = configuration.MustNotBeNull(message: RegisterWriteStoreConfigurationRequired);

            WriteStoreOptions? options = configuration
                .GetSection<WriteStoreOptions>()
                .Get<WriteStoreOptions>();

            return container.RegisterWriteStore<TAggregate, TIdentity>(options: options);
        }

        /// <summary>
        /// Registers default persistence services for an aggregate without replacing explicit registrations.
        /// </summary>
        /// <typeparam name="TAggregate">The aggregate whose history the store manages.</typeparam>
        /// <typeparam name="TIdentity">The type of the aggregate identifier.</typeparam>
        /// <param name="options">The provider selection, or <see langword="null"/> to use the in-memory default.</param>
        /// <returns>The container with the registrations applied.</returns>
        /// <remarks>External providers must register their own stream or write store. The in-memory fallback is available only for the in-memory selection.</remarks>
        public Container RegisterWriteStore<TAggregate, TIdentity>(WriteStoreOptions? options = default)
            where TAggregate : Aggregate, new()
            where TIdentity : struct
        {
            _ = container.MustNotBeNull(message: RegisterWriteStoreContainerRequired);

            options ??= WriteStoreOptions.Default;

            _ = Dispatcher.Configure(container);
            RegisterIdempotency<TAggregate, TIdentity>(container);
            _ = RegistrationFallbacks.Register<ITransform<TAggregate>, ReflectionTransform<TAggregate>>(container, Lifestyle.Scoped);

            if (options.Type == InMemoryStream<TIdentity>.InMemory)
            {
                _ = RegistrationFallbacks.Register<IStream<TIdentity>, InMemoryStream<TIdentity>>(container, Lifestyle.Singleton);
                _ = RegistrationFallbacks.Register<IWriteStore<TAggregate, TIdentity>, WriteStore<TAggregate, TIdentity>>(container, Lifestyle.Transient);
            }

            return container;
        }
    }
}