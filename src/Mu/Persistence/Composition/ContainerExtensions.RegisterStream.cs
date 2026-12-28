namespace Mu.Persistence.Composition;

using Light.GuardClauses;
using Mu.Communications.PubSub;
using Mu.Composition;
using Mu.Modelling.Services;
using Mu.Modelling.State;
using SimpleInjector;
using static Mu.Persistence.Composition.ContainerExtensions_Resources;

public static partial class ContainerExtensions
{
    extension(Container container)
    {
        /// <summary>
        /// Binds a caller-owned, thread-safe stream to one aggregate's write store.
        /// Aggregates sharing an identity type may use different streams.
        /// </summary>
        /// <typeparam name="TAggregate">The aggregate whose history the store manages.</typeparam>
        /// <typeparam name="TIdentity">The type of the aggregate identifier.</typeparam>
        /// <param name="stream">The stream shared by all write stores for this aggregate. The caller manages its lifetime.</param>
        /// <returns>The container with the registrations applied.</returns>
        public Container RegisterStream<TAggregate, TIdentity>(IStream<TIdentity> stream)
            where TAggregate : Aggregate, new()
            where TIdentity : struct
        {
            _ = container.MustNotBeNull(message: RegisterStreamContainerRequired);
            _ = stream.MustNotBeNull(message: RegisterStreamStreamRequired);

            _ = Dispatcher.Configure(container);
            RegisterIdempotency<TAggregate, TIdentity>(container);
            _ = RegistrationFallbacks.Register<ITransform<TAggregate>, ReflectionTransform<TAggregate>>(container, Lifestyle.Scoped);

            container.Register<IWriteStore<TAggregate, TIdentity>>(
                () => new WriteStore<TAggregate, TIdentity>(stream, container.GetInstance<ITransform<TAggregate>>()),
                Lifestyle.Transient);

            return container;
        }
    }
}