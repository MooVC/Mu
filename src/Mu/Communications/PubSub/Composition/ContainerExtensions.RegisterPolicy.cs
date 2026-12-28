namespace Mu.Communications.PubSub.Composition;

using Light.GuardClauses;
using Mu.Communications.Messaging;
using Mu.Composition;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using SimpleInjector;
using static Mu.Communications.PubSub.Composition.ContainerExtensions_Resources;

/// <summary>
/// Registers independent consumers of committed facts.
/// </summary>
public static partial class ContainerExtensions
{
    extension(Container container)
    {
        /// <summary>
        /// Subscribes an untyped policy to all published events for one aggregate, including historical events.
        /// </summary>
        /// <typeparam name="TAggregate">The aggregate that emitted the facts.</typeparam>
        /// <typeparam name="TIdentity">The aggregate identity type.</typeparam>
        /// <typeparam name="TPolicy">The policy implementation.</typeparam>
        /// <param name="name">A stable subscription name. Defaults to the full name of the policy type.</param>
        /// <returns>The container with the policy registered.</returns>
        public Container RegisterPolicy<TAggregate, TIdentity, TPolicy>(string? name = default)
            where TAggregate : Aggregate
            where TIdentity : struct
            where TPolicy : class, IPolicy
        {
            Register<TPolicy>(container, name);

            Dispatcher.Register<TAggregate, TIdentity, Fact<TAggregate>, TPolicy>(
                container,
                name,
                static (policy, @event, token) => policy.Apply(@event, token));

            return container;
        }

        /// <summary>
        /// Subscribes one policy to committed facts. Each delivery resolves the policy in a fresh scope.
        /// </summary>
        /// <typeparam name="TAggregate">The aggregate that emitted the fact.</typeparam>
        /// <typeparam name="TIdentity">The aggregate identity type.</typeparam>
        /// <typeparam name="TFact">The committed fact type.</typeparam>
        /// <typeparam name="TPolicy">The policy implementation.</typeparam>
        /// <param name="name">A stable subscription name. Defaults to the full name of the policy type.</param>
        /// <returns>The container with the policy registered.</returns>
        public Container RegisterPolicy<TAggregate, TIdentity, TFact, TPolicy>(string? name = default)
            where TAggregate : Aggregate
            where TIdentity : struct
            where TFact : Fact<TAggregate>
            where TPolicy : class, IPolicy<TFact, TIdentity>
        {
            if (typeof(TFact).IsAbstract)
            {
                throw new InvalidOperationException(RegisterPolicyConcreteFactRequired);
            }

            Register<TPolicy>(container, name);

            Dispatcher.Register<TAggregate, TIdentity, TFact, TPolicy>(
                container,
                name,
                static (policy, @event, token) => policy.Apply((Event<TFact, TIdentity>)@event, token));

            return container;
        }
    }

    private static void Register<TPolicy>(Container container, string? name)
        where TPolicy : class
    {
        _ = container.MustNotBeNull(message: RegisterPolicyContainerRequired);

        if (name is not null)
        {
            _ = name.MustNotBeNullOrWhiteSpace(message: RegisterPolicyNameRequired);
        }

        _ = RegistrationFallbacks.Register<TPolicy, TPolicy>(container, container.Options.DefaultScopedLifestyle ?? Lifestyle.Transient);
    }
}