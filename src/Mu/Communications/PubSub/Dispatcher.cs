namespace Mu.Communications.PubSub;

using Microsoft.Extensions.DependencyInjection;
using MooVC;
using Mu.Auditing;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub.Configuration;
using Mu.Communications.Tracing;
using Mu.Composition;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using Mu.Persistence;
using SimpleInjector;
using SimpleInjector.Lifestyles;
using static Mu.Communications.PubSub.Dispatcher_Resources;
using AuditScope = Mu.Auditing.Scope;
using DependencyScope = SimpleInjector.Scope;

/// <summary>
/// Matches subscriptions to their delivery stores and invokes each consumer in its own dependency scope.
/// </summary>
internal sealed partial class Dispatcher
    : IDispatcher
{
    private readonly Container _container;
    private readonly Dictionary<(Type Fact, Type Consumer), Route> _registrations = [];
    private readonly Lazy<Dictionary<Subscription, Route>> _routes;

    private Dispatcher(Container container)
    {
        _container = container;
        _routes = new(CreateRoutes);
    }

    /// <inheritdoc />
    public IReadOnlyCollection<Subscription> Subscriptions => _routes.Value.Keys;

    /// <summary>Gets the delivery settings registered for this host.</summary>
    /// <value>The configured polling interval and retry settings, or the defaults when none are registered.</value>
    internal DeliveryOptions Options => _container.GetInstance<DeliveryOptions>();

    /// <inheritdoc />
    public async Task<int> Dispatch(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        DeliveryStatus[] results = await Task
            .WhenAll(Subscriptions.Select(subscription => Deliver(subscription, cancellationToken)))
            .ConfigureAwait(false);

        return results.Count(result => result != DeliveryStatus.Idle);
    }

    /// <summary>Registers a dispatcher and default delivery settings if the container has no dispatcher.</summary>
    /// <param name="container">The container that owns the dispatcher.</param>
    /// <returns>The existing or newly registered dispatcher.</returns>
    internal static Dispatcher Configure(Container container)
    {
        if (container.ContainerScope.GetItem(typeof(Dispatcher)) is not Dispatcher dispatcher)
        {
            dispatcher = new Dispatcher(container);
            container.ContainerScope.SetItem(typeof(Dispatcher), dispatcher);
            container.RegisterInstance<IDispatcher>(dispatcher);
            _ = RegistrationFallbacks.Register<DeliveryOptions, DeliveryOptions>(container, Lifestyle.Singleton);
        }

        return dispatcher;
    }

    /// <summary>
    /// Registers a consumer for a fact type.
    /// An explicit subscription name takes precedence over the generated default.
    /// </summary>
    /// <typeparam name="TAggregate">The aggregate that produces the facts.</typeparam>
    /// <typeparam name="TIdentity">The type of the aggregate identifier.</typeparam>
    /// <typeparam name="TFact">The fact type the consumer receives.</typeparam>
    /// <typeparam name="TConsumer">The consumer resolved for each delivery.</typeparam>
    /// <param name="container">The container that provides the consumer and the aggregate store.</param>
    /// <param name="name">The stable subscription name, or <see langword="null"/> to use the consumer type name.</param>
    /// <param name="invoke">The callback that passes an event to the consumer.</param>
    internal static void Register<TAggregate, TIdentity, TFact, TConsumer>(
        Container container,
        string? name,
        Func<TConsumer, Event, CancellationToken, Task> invoke)
        where TAggregate : Aggregate
        where TIdentity : struct
        where TFact : Fact<TAggregate>
        where TConsumer : class
    {
        Dispatcher dispatcher = Configure(container);

        // A named registration takes precedence over the generated default in either registration order.
        (Type Fact, Type Consumer) key = (typeof(TFact), typeof(TConsumer));

        if (dispatcher._registrations.TryGetValue(key, out Route? existing))
        {
            if (name is null || existing.Name == name)
            {
                return;
            }

            if (existing.Name is not null)
            {
                throw new InvalidOperationException(RegisterConflictingName.Format(key.Consumer, key.Fact));
            }
        }

        dispatcher._registrations[key] = new Route(
            name,
            () => container.GetInstance<IWriteStore<TAggregate, TIdentity>>().Delivery
                ?? throw new InvalidOperationException(DeliverStoreRequired.Format(typeof(TAggregate))),
            (@event, token) => invoke(container.GetInstance<TConsumer>(), @event, token));
    }

    /// <summary>Connects a subscriber's received events to the registered consumer.</summary>
    /// <param name="subscription">The subscription that identifies the consumer.</param>
    /// <param name="subscriber">The subscriber that raises the events.</param>
    internal void Subscribe(Subscription subscription, ISubscriber subscriber)
    {
        Route route = _routes.Value[subscription];
        subscriber.Received += (_, @event, token) => route.Invoke(@event, token);
    }

    /// <summary>Attempts to deliver the next eligible event in a new dependency scope.</summary>
    /// <param name="subscription">The subscription to check for pending events.</param>
    /// <param name="cancellationToken">A token that can cancel delivery.</param>
    /// <param name="receive">The subscriber callback, or <see langword="null"/> to invoke the registered consumer directly.</param>
    /// <returns>The outcome of the attempt, including whether the subscription was idle.</returns>
    internal async Task<DeliveryStatus> Deliver(
        Subscription subscription,
        CancellationToken cancellationToken,
        Func<Event, CancellationToken, Task>? receive = default)
    {
        Route route = _routes.Value[subscription];
        await using DependencyScope scope = AsyncScopedLifestyle.BeginScope(_container);

        return await route.Resolve()
            .Deliver(subscription, Invoke, cancellationToken)
            .ConfigureAwait(false);

        async Task Invoke(Event @event, CancellationToken token)
        {
            IServiceProvider services = _container;
            using IDisposable? audit = services.GetService<IScopeManager>()?.Begin(AuditScope.Internal);
            using IDisposable? trace = services.GetService<IScribe>()?.Set(@event.Ledger);

            await (receive ?? route.Invoke)(@event, token).ConfigureAwait(false);
        }
    }

    /// <summary>Checks that each subscription can resolve its delivery store before polling starts.</summary>
    /// <returns>A task that completes when all stores have been resolved.</returns>
    internal async Task Verify()
    {
        foreach (Route route in _routes.Value.Values)
        {
            await using DependencyScope scope = AsyncScopedLifestyle.BeginScope(_container);
            _ = route.Resolve();
        }
    }

    private Dictionary<Subscription, Route> CreateRoutes()
    {
        var routes = new Dictionary<Subscription, Route>();
        var names = new HashSet<(Type Fact, string Name)>();
        DeliveryOptions options = Options;

        foreach (((Type fact, Type consumer), Route route) in _registrations)
        {
            // Reject invalid dependency graphs before consuming any event or spending a retry.
            _ = _container.GetRegistration(consumer, throwOnFailure: true)!.BuildExpression();
            string name = route.Name ?? consumer.FullName ?? consumer.Name;

            if (!names.Add((fact, name)))
            {
                throw new InvalidOperationException(CreateRoutesDuplicateName.Format(name, fact));
            }

            routes.Add(new Subscription(name, fact, options.MaxAttempts, options.RetryDelay), route);
        }

        return routes;
    }
}