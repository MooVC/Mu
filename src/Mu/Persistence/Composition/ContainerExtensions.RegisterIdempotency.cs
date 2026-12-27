namespace Mu.Persistence.Composition;

using Microsoft.AspNetCore.Http;
using Mu.Communications.Mediation;
using Mu.Composition;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using Mu.Persistence.Configuration;
using SimpleInjector;

public static partial class ContainerExtensions
{
    private static readonly object _decoratedStores = new();

    private static void RegisterIdempotency<TAggregate, TIdentity>(Container container)
        where TAggregate : Aggregate
        where TIdentity : struct
    {
        HashSet<Type> stores = container.ContainerScope.GetOrSetItem(_decoratedStores, static (_, _) => new HashSet<Type>());

        if (!stores.Add(typeof(IWriteStore<TAggregate, TIdentity>)))
        {
            return;
        }

        _ = RegistrationFallbacks.Register<IdempotencyOptions, IdempotencyOptions>(container, Lifestyle.Singleton);
        _ = RegistrationFallbacks.Register<IHttpContextAccessor, HttpContextAccessor>(container, Lifestyle.Singleton);

        // Match the request's aggregate, not just its identity type. Different aggregates can share Guid.
        container.RegisterDecorator(
            typeof(IHandler<,>),
            context => typeof(IdempotencyHandler<,,,>).MakeGenericType(
                typeof(TAggregate), typeof(TIdentity), context.ServiceType.GenericTypeArguments[0], context.ServiceType.GenericTypeArguments[1]),
            container.Options.DefaultScopedLifestyle ?? Lifestyle.Transient,
            context => IsMutation(context.ServiceType.GenericTypeArguments[0]));

        static bool IsMutation(Type request)
        {
            return typeof(Creational<TAggregate>).IsAssignableFrom(request)
                || typeof(Transitional<TAggregate, TIdentity>).IsAssignableFrom(request);
        }
    }
}