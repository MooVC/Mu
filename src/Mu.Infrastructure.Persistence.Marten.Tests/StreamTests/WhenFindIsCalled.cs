namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using System.Collections.Immutable;
using global::Marten;
using Mu.Communications.Messaging;
using Mu.Persistence;

[Category("Integration")]
[Explicit]
[ClassDataSource<PostgreSqlDatabase>(Shared = SharedType.PerAssembly)]
public sealed class WhenFindIsCalled(PostgreSqlDatabase database)
{
    [Test]
    public async Task GivenRenamedFactThenOnlyReplaysThroughItsRegisteredAlias()
    {
        // Arrange
        Guid identity = Guid.NewGuid();
        await using IDocumentStore documents = database.OpenStore();
        var writer = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
        var original = new Account.Credited(20);
        _ = await writer.Initiate([original], identity, CancellationToken.None);
        var renamed = new Dictionary<string, Type> { [Account.CreditAlias] = typeof(Account.Deposited) };
        var missing = new Dictionary<string, Type> { ["unrelated"] = typeof(Account.Credited) };
        var reader = new Stream<Account, Guid>(documents, Account.Category, renamed);
        var incompatible = new Stream<Account, Guid>(documents, Account.Category, missing);
        var broken = new Dictionary<string, Type> { [Account.CreditAlias] = typeof(Account.Incompatible) };
        var lossy = new Stream<Account, Guid>(documents, Account.Category, broken);
        var filter = new IStream<Guid>.FindOptions(Identity: identity);

        // Act
        ImmutableArray<Event> events = await reader.Find(filter, CancellationToken.None);

        // Assert
        Event persisted = await Assert.That(events).HasSingleItem();
        var expected = new Account.Deposited(original.Amount, original.Identity, original.Proposed);
        _ = await Assert.That(persisted.Fact).IsEqualTo(expected);
        _ = await Assert.ThrowsAsync<InvalidDataException>(() => incompatible.Find(filter, CancellationToken.None));
        _ = await Assert.ThrowsAsync<InvalidDataException>(() => lossy.Find(filter, CancellationToken.None));
    }

    [Test]
    public async Task GivenEqualIdentitiesWithDifferentDecimalScalesThenFindsTheSameStream()
    {
        // Arrange
        const decimal initial = 1.0m;
        const decimal equivalent = 1.00m;
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, decimal>(documents, Account.Category, Account.FactTypes);
        var original = new Account.Credited(10);
        _ = await subject.Initiate([original], initial, CancellationToken.None);

        // Act
        ImmutableArray<Event> history = await subject.Find(new(Identity: equivalent), CancellationToken.None);

        // Assert
        _ = await Assert.That(history.Single().Fact).IsEqualTo(original);
        _ = await Assert.ThrowsAsync<StreamConcurrencyException>(() => subject.Initiate([original], equivalent, CancellationToken.None));
    }

    [Test]
    public async Task GivenMultipleIdentitiesAndCategoriesThenScopesWildcardAndExactLookups()
    {
        // Arrange
        const int identity = 123;
        const int otherIdentity = 456;
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, int>(documents, Account.Category, Account.FactTypes);
        var other = new Stream<Account, int>(documents, "accounts-archived", Account.FactTypes);
        var original = new Account.Credited(10);
        var alternate = new Account.Credited(20);
        _ = await subject.Initiate([original], identity, CancellationToken.None);
        _ = await subject.Initiate([alternate], otherIdentity, CancellationToken.None);
        _ = await other.Initiate([new Account.Credited(30)], identity, CancellationToken.None);

        // Act
        ImmutableArray<Event> all = await subject.Find(new(), CancellationToken.None);
        ImmutableArray<Event> exact = await subject.Find(new(Identity: identity), CancellationToken.None);

        // Assert
        _ = await Assert.That(all.Select(item => item.Fact)).IsEquivalentTo(new[] { original, alternate });
        Event selected = await Assert.That(exact).HasSingleItem();
        _ = await Assert.That(selected.Fact).IsEqualTo(original);
    }

    [Test]
    public async Task GivenInclusiveFiltersThenMatchesFactTypesTimesAndStreamRevisions()
    {
        // Arrange
        const ulong firstRevision = 1;
        Guid identity = Guid.NewGuid();
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
        DateTimeOffset proposed = DateTimeOffset.UnixEpoch.AddTicks(1);
        var credit = new Account.Credited(10, Guid.NewGuid(), proposed);
        var close = new Account.Closed(Guid.NewGuid(), proposed.AddTicks(1));
        DateTimeOffset committed = await subject.Initiate([credit, close], identity, CancellationToken.None);

        // Act
        ImmutableArray<Event> types = await subject.Find(new(Facts: [typeof(Account.Closed)]), CancellationToken.None);
        ImmutableArray<Event> dates = await subject.Find(new(Proposed: (proposed, proposed)), CancellationToken.None);
        ImmutableArray<Event> revisions = await subject.Find(new(Revision: (firstRevision, firstRevision)), CancellationToken.None);
        ImmutableArray<Event> batch = await subject.Find(new(Committed: (committed, committed)), CancellationToken.None);
        ImmutableArray<Event> earlier = await subject.Find(new(Committed: (proposed, proposed)), CancellationToken.None);

        // Assert
        _ = await Assert.That(types.Single().Fact).IsEqualTo(close);
        _ = await Assert.That(dates.Single().Fact).IsEqualTo(credit);
        _ = await Assert.That(revisions.Single().Fact).IsEqualTo(credit);
        _ = await Assert.That(batch.Length).IsEqualTo(2);
        _ = await Assert.That(batch[0].Fact).IsEqualTo(credit);
        _ = await Assert.That(batch[1].Fact).IsEqualTo(close);
        _ = await Assert.That(earlier).IsEmpty();
    }
}