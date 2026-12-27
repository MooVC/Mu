namespace Mu.Infrastructure.Persistence.Marten.Composition.ContainerExtensionsTests;

using System.Collections.Immutable;
using global::Marten;
using Mu.Communications.Messaging;
using Mu.Modelling.Services;
using Mu.Modelling.State;
using Mu.Persistence;
using Mu.Persistence.Composition;
using SimpleInjector;
using SimpleInjector.Lifestyles;

[Category("Integration")]
[Explicit]
[ClassDataSource<PostgreSqlDatabase>(Shared = SharedType.PerAssembly)]
public sealed partial class WhenRegisterMartenIsCalled(PostgreSqlDatabase database)
{
    [Test]
    public async Task GivenPersistedChangesWhenReopenedThenReplaysHistoryAndContinuesFromLastRevision()
    {
        // Arrange
        const int openingBalance = 50;
        const int increase = 20;
        const ulong firstRevision = 1;
        const ulong thirdRevision = 3;
        string schema = PostgreSqlDatabase.NewSchema();
        Guid identity = Guid.NewGuid();
        var credit = new Account.Credit();
        var opening = new Account.Credited(openingBalance);
        Revision initial;
        Revision committed;

        await using (IDocumentStore documents = database.OpenStore(schema))
        using (Container container = Compose(documents))
        using (Scope scope = AsyncScopedLifestyle.BeginScope(container))
        {
            IWriteStore<Account, Guid> store = container.GetInstance<IWriteStore<Account, Guid>>();
            initial = await store.Save(new Account().Propose(opening, credit), identity, CancellationToken.None);
            Account? account = await store.Get(identity, ulong.MaxValue, CancellationToken.None);

            Account changed = account!
                .Propose(new Account.Credited(increase), credit)
                .Propose(new Account.Credited(increase), credit);

            committed = await store.Save(changed, identity, CancellationToken.None);
        }

        // Act
        await using IDocumentStore restarted = database.OpenStore(schema);
        using Container application = Compose(restarted);
        using Scope current = AsyncScopedLifestyle.BeginScope(application);
        IWriteStore<Account, Guid> restored = application.GetInstance<IWriteStore<Account, Guid>>();
        Account? original = await restored.Get(identity, firstRevision, CancellationToken.None);
        Account? latest = await restored.Get(identity, ulong.MaxValue, CancellationToken.None);
        Revision unchanged = await restored.Save(latest!, identity, CancellationToken.None);
        var stream = new Stream<Account, Guid>(restarted, Account.Category, Account.FactTypes);
        ImmutableArray<Event> events = await stream.Find(new(Identity: identity), CancellationToken.None);
        Revision next = await restored.Save(latest!.Propose(new Account.Credited(increase), credit), identity, CancellationToken.None);

        // Assert
        _ = await Assert.That(original!.Balance).IsEqualTo(openingBalance);
        _ = await Assert.That(original.Revision).IsEqualTo(initial);
        _ = await Assert.That(latest!.Balance).IsEqualTo(openingBalance + (2 * increase));
        _ = await Assert.That(latest.Revision).IsEqualTo(committed);
        _ = await Assert.That(committed.Number).IsEqualTo(thirdRevision);
        _ = await Assert.That(unchanged).IsEqualTo(committed);
        _ = await Assert.That(events.Length).IsEqualTo(3);
        _ = await Assert.That(events[0].Fact).IsEqualTo(opening);
        _ = await Assert.That(events[1].CommittedAt).IsEqualTo(committed.InitiatedAt);
        _ = await Assert.That(events[2].CommittedAt).IsEqualTo(committed.InitiatedAt);
        _ = await Assert.That(next.Number).IsEqualTo(thirdRevision + 1);
    }

    private static Container Compose(IDocumentStore documents)
    {
        var container = new Container();
        container.Options.DefaultScopedLifestyle = new AsyncScopedLifestyle();
        container.RegisterInstance<IServiceProvider>(container);
        container.Collection.Register<ITransform<Account, Account.Credited>>([typeof(Account.Credit)], Lifestyle.Scoped);
        _ = container.RegisterWriteStore<Account, Guid>();
        _ = container.RegisterMarten<Account, Guid>(documents, Account.Category, Account.FactTypes);
        container.Verify();

        return container;
    }
}