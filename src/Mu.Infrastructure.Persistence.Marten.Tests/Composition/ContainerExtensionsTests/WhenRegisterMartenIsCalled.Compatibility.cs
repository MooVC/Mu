namespace Mu.Infrastructure.Persistence.Marten.Composition.ContainerExtensionsTests;

using System.Collections.Immutable;
using System.Text.Json;
using global::Marten;
using Mu.Communications.Messaging;
using Mu.Modelling.State;
using Mu.Persistence;
using SimpleInjector;
using SimpleInjector.Lifestyles;

public sealed partial class WhenRegisterMartenIsCalled
{
    [Test]
    public async Task GivenAHistoricalCreditWithoutABonusThenReplaysAndAppendsAnUpdatedCredit()
    {
        // Arrange
        // Freeze the 0.3.0 envelope and stream key so the current writer cannot change the baseline.
        const string streamKey = "mu:YWNjb3VudHM=:\"01234567-89ab-cdef-0123-456789abcdef\"";
        const string envelope = """
            {
              "Alias": "credited-v1",
              "CommittedAt": "2026-12-27T11:00:01.1234567+00:00",
              "Identity": "02030405-0607-0809-0a0b-0c0d0e0f0102",
              "Proposed": "2026-12-27T11:00:00.1234567+00:00",
              "Data": {
                "Amount": 50,
                "Model": {
                  "Assembly": "Mu.Infrastructure.Persistence.Marten.Tests",
                  "Name": "Account",
                  "Namespace": "Mu.Infrastructure.Persistence.Marten"
                },
                "Identity": "02030405-0607-0809-0a0b-0c0d0e0f0102",
                "Proposed": "2026-12-27T11:00:00.1234567+00:00"
              }
            }
            """;

        const int openingBalance = 50;
        const int increase = 20;
        const int bonus = 5;
        const ulong firstRevision = 1;
        var identity = new Guid("01234567-89ab-cdef-0123-456789abcdef");
        Fact original = JsonSerializer.Deserialize<Fact>(envelope)!;
        string schema = PostgreSqlDatabase.NewSchema();

        await using (IDocumentStore documents = database.OpenStore(schema))
        {
            await using IDocumentSession session = documents.LightweightSession();
            _ = session.Events.StartStream(streamKey, original);
            await session.SaveChangesAsync(CancellationToken.None);
        }

        // Act
        await using IDocumentStore restarted = database.OpenStore(schema);
        using Container application = Compose(restarted);
        using Scope current = AsyncScopedLifestyle.BeginScope(application);
        IWriteStore<Account, Guid> store = application.GetInstance<IWriteStore<Account, Guid>>();
        Account? restored = await store.Get(identity, ulong.MaxValue, CancellationToken.None);
        var credit = new Account.Credited(increase) { Bonus = bonus };
        Revision next = await store.Save(restored!.Propose(credit, new Account.Credit()), identity, CancellationToken.None);
        Account? historical = await store.Get(identity, firstRevision, CancellationToken.None);
        Account? latest = await store.Get(identity, ulong.MaxValue, CancellationToken.None);
        var stream = new Stream<Account, Guid>(restarted, Account.Category, Account.FactTypes);
        ImmutableArray<Event> events = await stream.Find(new(Identity: identity), CancellationToken.None);

        // Assert
        var expected = new Account.Credited(openingBalance, original.Identity, original.Proposed);
        _ = await Assert.That(events.Length).IsEqualTo(2);
        _ = await Assert.That(events[0].Fact).IsEqualTo(expected);
        _ = await Assert.That(events[1].Fact).IsEqualTo(credit);
        _ = await Assert.That(historical!.Balance).IsEqualTo(openingBalance);
        _ = await Assert.That(historical.Revision).IsEqualTo(new Revision(original.CommittedAt, firstRevision));
        _ = await Assert.That(next.Number).IsEqualTo(firstRevision + 1);
        _ = await Assert.That(latest!.Balance).IsEqualTo(openingBalance + increase + bonus);
        _ = await Assert.That(latest.Revision).IsEqualTo(next);
    }
}