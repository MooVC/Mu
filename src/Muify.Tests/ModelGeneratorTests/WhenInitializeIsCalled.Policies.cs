namespace Muify.ModelGeneratorTests;

using System.Collections.Immutable;
using Microsoft.AspNetCore.Builder;
using Mu;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;
using Mu.Communications.PubSub.Configuration;
using Mu.Composition;
using Mu.Configuration;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using Mu.Persistence;
using SimpleInjector;

public sealed partial class WhenInitializeIsCalled
{
    private static readonly TimeSpan _deliveryTimeout = TimeSpan.FromSeconds(15);

    [Test]
    [Arguments(nameof(IpcType.Grpc))]
    [Arguments(nameof(IpcType.WebApi))]
    public async Task GivenTwoPoliciesWhenTheClientRepeatsAMutationThenOnlyTheFailedPolicyIsRetriedInAFreshScope(string transport)
    {
        // Arrange
        const int expectedPolicies = 2;
        const int expectedAttempts = 3;
        const int expectedRetries = 1;
        const ulong initialRevision = 1;
        string unit = $"AccountPolicies{transport}";
        string qualifier = $"{HostingAreaNamespace}.{unit}";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unit), qualifier);
        Type open = await CompileRetryFeature(domain, "Open", CreatePolicyFeatureSource(qualifier));
        Type log = open.Assembly.GetType($"{open.Namespace}.Audit+Log", throwOnError: true)!;
        Type email = open.Assembly.GetType($"{open.Namespace}.Receipts.Email", throwOnError: true)!;
        var probe = new PolicyProbe();
        await using WebApplication host = BuildRetryHost(transport, [open]);
        Container local = host.GetMuContainer()!;
        local.Register(probe.CreateScope, Lifestyle.Scoped);
        local.RegisterInstance(new DeliveryOptions { PollInterval = TimeSpan.FromMilliseconds(20), RetryDelay = TimeSpan.FromMilliseconds(40) });
        await host.StartAsync();
        await using WebApplication consumer = BuildRetryConsumer(host, transport, open);
        Container remote = consumer.GetMuContainer()!;
        UseCase original = CreateMutation(open, HostingPayload);
        UseCase duplicate = CreateMutation(open, HostingPayload, original);
        IDispatcher dispatcher = local.GetInstance<IDispatcher>();

        // Act
        Result<Guid> created = await ExecuteMutation<Guid>(remote, original);
        Result<Guid> replayed = await ExecuteMutation<Guid>(remote, duplicate);
        await probe.Completed.WaitAsync(_deliveryTimeout);
        IStream<Guid> stream = local.GetInstance<IStream<Guid>>();
        ImmutableArray<Event> history = await stream.Find(new IStream<Guid>.FindOptions(), CancellationToken.None);
        await host.StopAsync();

        // Assert
        _ = await Assert.That(replayed.Value).IsEqualTo(created.Value);
        _ = await Assert.That(history).HasSingleItem();
        _ = await Assert.That(remote.GetRegistration<IDispatcher>(throwOnFailure: false)).IsNull();
        _ = await Assert.That(dispatcher.Subscriptions.Count).IsEqualTo(expectedPolicies);
        _ = await Assert.That(local.GetRegistration(log, throwOnFailure: true)!.Lifestyle).IsSameReferenceAs(local.Options.DefaultScopedLifestyle);
        _ = await Assert.That(local.GetRegistration(email, throwOnFailure: true)!.Lifestyle).IsSameReferenceAs(local.Options.DefaultScopedLifestyle);
        _ = await Assert.That(probe.Attempts.Where(attempt => attempt.Policy == log.Name)).HasSingleItem();
        _ = await Assert.That(probe.Attempts.Count(attempt => attempt.Policy == email.Name)).IsEqualTo(1 + expectedRetries);
        _ = await Assert.That(probe.Attempts.Select(attempt => attempt.Scope).Distinct().Count()).IsEqualTo(expectedAttempts);
        _ = await Assert.That(probe.Attempts.All(attempt => attempt.Origin == new Reference<Guid>(created.Value, initialRevision))).IsTrue();
        _ = await Assert.That(probe.Attempts.All(attempt => attempt.Payload == HostingPayload)).IsTrue();
    }

    [Test]
    public async Task GivenTwoHostedMutationsWithoutPoliciesWhenConsumersSubscribeLaterThenEachReceivesEveryCommittedFactOnce()
    {
        // Arrange
        const string auditName = "audit";
        const string unit = "AccountPublished";
        const string transport = nameof(IpcType.WebApi);
        const int expectedFacts = 2;
        string qualifier = $"{HostingAreaNamespace}.{unit}";
        HostingProject domain = await CompileHostingProject(CreateHostingDomainSource(unit), qualifier);
        Type open = await CompileRetryFeature(domain, "Open", CreateHostingFeatureSource(qualifier, "Open"));
        Type import = await CompileRetryFeature(domain, "Import", CreateHostingFeatureSource(qualifier, "Import"));
        await using WebApplication host = BuildRetryHost(transport, [open, import]);
        Container local = host.GetMuContainer()!;
        await host.StartAsync();
        IDispatcher dispatcher = local.GetInstance<IDispatcher>();
        IStream<Guid> stream = local.GetInstance<IStream<Guid>>();
        var delivery = (IDeliveryStore)stream;
        Type aggregate = domain.Assembly.GetType($"{qualifier}.{unit}", throwOnError: true)!;
        Type facts = typeof(Fact<>).MakeGenericType(aggregate);
        await using WebApplication consumer = BuildRetryConsumer(host, transport, open);
        Container remote = consumer.GetMuContainer()!;
        UseCase original = CreateMutation(open, HostingPayload);
        UseCase duplicate = CreateMutation(open, HostingPayload, original);
        UseCase other = CreateMutation(import, HostingPayload);

        // Act
        Result<Guid> created = await ExecuteMutation<Guid>(remote, original);
        Result<Guid> retried = await ExecuteMutation<Guid>(remote, duplicate);
        _ = await ExecuteMutation<Guid>(local, other, local: true);
        ImmutableArray<Event> history = await stream.Find(new IStream<Guid>.FindOptions(), CancellationToken.None);
        await host.StopAsync();
        (List<Event> Events, DeliveryStatus Last) audit = await ReadPublishedFacts(delivery, new Subscription(auditName, facts), expectedFacts);
        (List<Event> Events, DeliveryStatus Last) billing = await ReadPublishedFacts(delivery, new Subscription("billing", facts), expectedFacts);
        (List<Event> Events, DeliveryStatus Last) resumed = await ReadPublishedFacts(delivery, new Subscription(auditName, facts), expectedFacts);

        // Assert
        _ = await Assert.That(retried.Value).IsEqualTo(created.Value);
        _ = await Assert.That(dispatcher.Subscriptions).IsEmpty();
        _ = await Assert.That(history.Length).IsEqualTo(expectedFacts);
        _ = await Assert.That(history.Select(message => message.Fact.GetType().Name)).IsEquivalentTo(["Opened", "Imported"]);
        _ = await Assert.That(audit.Events.SequenceEqual(history)).IsTrue();
        _ = await Assert.That(audit.Last).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(billing.Events.SequenceEqual(history)).IsTrue();
        _ = await Assert.That(billing.Last).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(resumed.Events).IsEmpty();
        _ = await Assert.That(resumed.Last).IsEqualTo(DeliveryStatus.Idle);
    }

    private static string CreatePolicyFeatureSource(string qualifier)
    {
        return CreateHostingFeatureSource(qualifier, "Open") + $$"""

            namespace {{qualifier}}.Open
            {
                using System;
                using System.Threading;
                using System.Threading.Tasks;
                using Mu.Communications.Messaging;
                using Mu.Communications.PubSub;
                using Mu.Modelling.State;

                public static class Audit
                {
                    public sealed class Log(Action<string, Reference<Guid>, string> record) : IPolicy<Opened, Guid>
                    {
                        public Task Apply(Event<Opened, Guid> @event, CancellationToken cancellationToken)
                        {
                            record(nameof(Log), @event.Origin, @event.Fact.Name);

                            return Task.CompletedTask;
                        }
                    }
                }

                namespace Receipts
                {
                    public sealed class Email(Action<string, Reference<Guid>, string> record) : IPolicy<Opened, Guid>
                    {
                        public Task Apply(Event<Opened, Guid> @event, CancellationToken cancellationToken)
                        {
                            record(nameof(Email), @event.Origin, @event.Fact.Name);

                            return Task.CompletedTask;
                        }
                    }
                }
            }
            """;
    }

    private static async Task<(List<Event> Events, DeliveryStatus Last)> ReadPublishedFacts(IDeliveryStore store, Subscription subscription, int expected)
    {
        var events = new List<Event>();
        DeliveryStatus last = DeliveryStatus.Idle;

        // Allow one final poll to confirm the subscription has caught up.
        for (int attempt = 0; attempt <= expected; attempt++)
        {
            last = await store.Deliver(subscription, Receive, CancellationToken.None);

            if (last != DeliveryStatus.Delivered)
            {
                break;
            }
        }

        return (events, last);

        Task Receive(Event message, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            events.Add(message);

            return Task.CompletedTask;
        }
    }
}