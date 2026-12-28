namespace Mu.Communications.PubSub.DispatcherTests;

using System.Threading.Channels;
using MooVC;
using Mu.Auditing;
using Mu.Auditing.Composition;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub.Composition;
using Mu.Communications.PubSub.Configuration;
using Mu.Communications.Tracing;
using Mu.Communications.Tracing.Composition;
using Mu.Persistence;
using Mu.Persistence.Composition;
using Mu.Testing;
using SimpleInjector;
using SimpleInjector.Lifestyles;
using AuditScope = Mu.Auditing.Scope;

public sealed class WhenDispatchIsCalled
{
    [Test]
    public async Task GivenCancelledTokenThenDoesNotResolveSubscriptions()
    {
        // Arrange
        using var container = new Container();
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, TestData.TestPolicy>();
        IDispatcher dispatcher = container.GetInstance<IDispatcher>();
        var cancellationToken = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => dispatcher.Dispatch(cancellationToken));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(cancellationToken);
    }

    [Test]
    public async Task GivenUnsupportedStoreThenReportsMissingDeliverySupport()
    {
        // Arrange
        using var container = new Container();
        IWriteStore<TestData.TestAggregate, Guid> store = Substitute.For<IWriteStore<TestData.TestAggregate, Guid>>();
        _ = store.Delivery.Returns((IDeliveryStore?)null);
        container.RegisterInstance(store);
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, TestData.TestPolicy>();
        IDispatcher dispatcher = container.GetInstance<IDispatcher>();

        // Act
        InvalidOperationException? error = await Assert.ThrowsAsync<InvalidOperationException>(() => dispatcher.Dispatch(CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.Message).IsEqualTo(Dispatcher_Resources.DeliverStoreRequired.Format(typeof(TestData.TestAggregate)));
    }

    [Test]
    public async Task GivenRejectedTransportThenRequeuesOnlyThatSubscriberAndPreservesTheOriginalEvent()
    {
        // Arrange
        var stream = new InMemoryStream<Guid>();
        var fact = new TestData.TestFact();
        DateTimeOffset committed = await stream.Initiate([fact], TestData.Identity, CancellationToken.None);
        var policy = new TestData.TestPolicy();
        var channel = Channel.CreateBounded<Event>(1);
        _ = channel.Writer.TryWrite(TestData.CreateEvent());
        using Container container = CreateContainer(stream);
        container.RegisterInstance(new DeliveryOptions { MaxAttempts = 2, RetryDelay = TimeSpan.Zero });
        container.RegisterInstance(new ForwardEvents(new InMemoryPublisher(channel.Writer)));
        container.RegisterInstance(policy);
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, TestData.TestPolicy>();
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, ForwardEvents>();
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, ForwardEvents>();
        IDispatcher dispatcher = container.GetInstance<IDispatcher>();
        Subscription forwarding = dispatcher.Subscriptions.Single(subscription => subscription.Name == typeof(ForwardEvents).FullName);

        // Act
        int initial = await dispatcher.Dispatch(CancellationToken.None);
        int repeated = await dispatcher.Dispatch(CancellationToken.None);
        int exhausted = await dispatcher.Dispatch(CancellationToken.None);
        DeadLetter failed = (await stream.GetDeadLetters(forwarding, CancellationToken.None)).Single();
        _ = channel.Reader.TryRead(out _);
        bool requeued = await stream.Retry(forwarding, failed.Position, CancellationToken.None);
        int retried = await dispatcher.Dispatch(CancellationToken.None);
        int complete = await dispatcher.Dispatch(CancellationToken.None);

        // Assert
        _ = await Assert.That(initial).IsEqualTo(2);
        _ = await Assert.That(repeated).IsEqualTo(1);
        _ = await Assert.That(exhausted).IsEqualTo(0);
        _ = await Assert.That(failed.Attempts).IsEqualTo(2);
        _ = await Assert.That(requeued).IsTrue();
        _ = await Assert.That(retried).IsEqualTo(1);
        _ = await Assert.That(complete).IsEqualTo(0);
        _ = await Assert.That(channel.Reader.TryRead(out Event? published)).IsTrue();
        Event<TestData.TestFact, Guid> applied = policy.Events.Single();
        _ = await Assert.That(published).IsEqualTo(applied);
        _ = await Assert.That(applied.Origin).IsEqualTo(TestData.CreateReference(TestData.Identity, 1));
        _ = await Assert.That(applied.Fact.Identity).IsEqualTo(fact.Identity);
        _ = await Assert.That(applied.CommittedAt).IsEqualTo(committed);
    }

    [Test]
    public async Task GivenTwoFactsThenEachPolicyRunsInItsOwnInternalScopeWithTheEventLedger()
    {
        // Arrange
        var stream = new InMemoryStream<Guid>();
        var first = new TestData.TestFact();
        var second = new TestData.TestFact();
        _ = await stream.Initiate([first, second], TestData.Identity, CancellationToken.None);
        using Container container = CreateContainer(stream);
        var observed = new Observations();
        container.RegisterInstance(observed);
        _ = container.RegisterScopeManager().RegisterScribe();
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, ScopedPolicy>();
        IDispatcher dispatcher = container.GetInstance<IDispatcher>();

        // Act
        _ = await dispatcher.Dispatch(CancellationToken.None);
        _ = await dispatcher.Dispatch(CancellationToken.None);
        int pending = await dispatcher.Dispatch(CancellationToken.None);

        // Assert
        _ = await Assert.That(observed.Causes).IsEquivalentTo(new[] { first.Identity, second.Identity });
        _ = await Assert.That(observed.Disposed).IsEqualTo(2);
        _ = await Assert.That(observed.Internal).IsEqualTo(2);
        _ = await Assert.That(container.GetInstance<IScopeManager>().Scope).IsEqualTo(AuditScope.External);
        _ = await Assert.That(pending).IsEqualTo(0);
    }

    private static Container CreateContainer(InMemoryStream<Guid> stream)
    {
        var container = new Container();
        container.Options.DefaultScopedLifestyle = new AsyncScopedLifestyle();
        container.RegisterInstance<IServiceProvider>(container);
        _ = container.RegisterStream<TestData.TestAggregate, Guid>(stream);

        return container;
    }

    public sealed class ForwardEvents(IPublisher transport)
        : IPolicy
    {
        public Task Apply(Event @event, CancellationToken cancellationToken)
        {
            return transport.Publish(cancellationToken, @event);
        }
    }

    public sealed class Observations
    {
        internal List<Guid> Causes { get; } = [];

        internal int Disposed { get; set; }

        internal int Internal { get; set; }
    }

    public sealed class ScopedPolicy(Observations observed, IScopeManager scopes, IScribe scribe)
        : IPolicy<TestData.TestFact, Guid>, IDisposable
    {
        public Task Apply(Event<TestData.TestFact, Guid> @event, CancellationToken cancellationToken)
        {
            using IDisposable lease = scribe.Next(new TestData.TestMutation(), out Ledger ledger);
            observed.Causes.Add(ledger.Causation);

            if (scopes.Scope == AuditScope.Internal)
            {
                observed.Internal++;
            }

            return Task.CompletedTask;
        }

        public void Dispose()
        {
            observed.Disposed++;
        }
    }
}