namespace Mu.Infrastructure.Persistence.Marten.Composition.ContainerExtensionsTests;

using System.Threading.Channels;
using global::Marten;
using Microsoft.AspNetCore.Builder;
using MooVC.Testing.Modelling.Account;
using MooVC.Testing.Modelling.Account.Open;
using Mu.Communications.Mediation;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;
using Mu.Communications.PubSub.Composition;
using Mu.Communications.PubSub.Configuration;
using Mu.Composition;
using SimpleInjector;
using SimpleInjector.Lifestyles;
using GeneratedAccount = MooVC.Testing.Modelling.Account.Account;

public sealed partial class WhenRegisterMartenIsCalled
{
    [Test]
    public async Task GivenRestartAfterGeneratedCommitThenOnlyTheFailedPolicyRepeatsAndItsChildRequestCommitsOnce()
    {
        // Arrange
        string schema = PostgreSqlDatabase.NewSchema();
        var request = new Open { Owner = new Owner("Ada") };
        var effects = new Effects();
        var channel = Channel.CreateUnbounded<Event>();
        var publisher = new InMemoryPublisher(channel.Writer);

        // Terminate the original host after saving the request, before starting its delivery worker.
        await using (IDocumentStore documents = database.OpenStore(schema))
        await using (WebApplication application = BuildHost(documents, out Container container))
        using (Scope scope = AsyncScopedLifestyle.BeginScope(container))
        {
            IMediator mediator = container.GetInstance<IMediator>();
            Result<Guid> first = await mediator.Execute<Open, Guid>(request, CancellationToken.None);
            Result<Guid> replay = await mediator.Execute<Open, Guid>(request, CancellationToken.None);
            _ = await Assert.That(replay.Value).IsEqualTo(first.Value);
            effects.Parent = first.Value;
        }

        // Act
        await using (IDocumentStore documents = database.OpenStore(schema))
        await using (WebApplication application = BuildDeliveryHost(documents, effects, publisher, out Container container))
        {
            IDispatcher dispatcher = container.GetInstance<IDispatcher>();
            _ = await Assert.That(await dispatcher.Dispatch(CancellationToken.None)).IsEqualTo(2);
            var persisted = new Stream<GeneratedAccount, Guid>(documents, GeneratedCategory, _generatedAliases);
            _ = await Assert.That(await persisted.Find(new(), CancellationToken.None)).HasSingleItem();
            _ = await Assert.That(channel.Reader.TryRead(out Event? original)).IsTrue();
            _ = await Assert.That(((Event<Opened, Guid>)original!).Origin.Identity).IsEqualTo(effects.Parent);
            _ = await Assert.That(effects.Attempts).IsEqualTo(1);
        }

        await using (IDocumentStore documents = database.OpenStore(schema))
        await using (WebApplication application = BuildDeliveryHost(documents, effects, publisher, out Container container))
        {
            IDispatcher dispatcher = container.GetInstance<IDispatcher>();

            // The forwarding policy can observe the child on either side of the policy's commit in the first pass.
            int firstPass = await dispatcher.Dispatch(CancellationToken.None);
            int secondPass = await dispatcher.Dispatch(CancellationToken.None);

            _ = await Assert.That(firstPass + secondPass).IsEqualTo(3);
            _ = await Assert.That(await dispatcher.Dispatch(CancellationToken.None)).IsEqualTo(0);
        }

        // Assert
        await using IDocumentStore restarted = database.OpenStore(schema);
        await using WebApplication host = BuildDeliveryHost(restarted, effects, publisher, out Container current);
        _ = await Assert.That(await current.GetInstance<IDispatcher>().Dispatch(CancellationToken.None)).IsEqualTo(0);
        using Scope active = AsyncScopedLifestyle.BeginScope(current);
        Result<Guid> child = await current.GetInstance<IMediator>().Execute<Open, Guid>(effects.Child, CancellationToken.None);
        _ = await Assert.That(effects.Attempts).IsEqualTo(2);
        _ = await Assert.That(effects.ObservedChildren.Single()).IsEqualTo(child.Value);
        _ = await Assert.That(channel.Reader.TryRead(out Event? published)).IsTrue();
        _ = await Assert.That(((Event<Opened, Guid>)published!).Origin.Identity).IsEqualTo(child.Value);
        _ = await Assert.That(channel.Reader.TryRead(out _)).IsFalse();
        var reader = new Stream<GeneratedAccount, Guid>(restarted, GeneratedCategory, _generatedAliases);
        _ = await Assert.That((await reader.Find(new(), CancellationToken.None)).Length).IsEqualTo(2);
    }

    private static WebApplication BuildDeliveryHost(IDocumentStore documents, Effects effects, IPublisher publisher, out Container container)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration["WriteStore:Type"] = "Marten";
        container = builder.AddMu();
        container.RegisterInstance(effects);
        container.RegisterInstance(new ForwardEvents(publisher));
        _ = container.RegisterPolicy<GeneratedAccount, Guid, ForwardEvents>();
        container.RegisterInstance(new DeliveryOptions { RetryDelay = TimeSpan.Zero });
        _ = container.RegisterMarten<GeneratedAccount, Guid>(documents, GeneratedCategory, _generatedAliases);
        _ = container.RegisterPolicy<GeneratedAccount, Guid, Opened, OpenChild>();
        WebApplication application = builder.BuildOpen();
        container.Verify();

        return application;
    }

    public sealed class Effects
    {
        internal int Attempts { get; set; }

        internal Open Child { get; } = new() { Owner = new Owner("Grace") };

        internal List<Guid> ObservedChildren { get; } = [];

        internal Guid Parent { get; set; }
    }

    public sealed class ForwardEvents(IPublisher transport)
        : IPolicy
    {
        public Task Apply(Event @event, CancellationToken cancellationToken)
        {
            return transport.Publish(cancellationToken, @event);
        }
    }

    public sealed class OpenChild(Effects effects, IMediator mediator)
        : IPolicy<Opened, Guid>
    {
        public async Task Apply(Event<Opened, Guid> @event, CancellationToken cancellationToken)
        {
            if (@event.Origin.Identity != effects.Parent)
            {
                effects.ObservedChildren.Add(@event.Origin.Identity);

                return;
            }

            _ = await mediator.Execute<Open, Guid>(effects.Child, cancellationToken);

            if (++effects.Attempts == 1)
            {
                throw new InvalidOperationException();
            }
        }
    }
}