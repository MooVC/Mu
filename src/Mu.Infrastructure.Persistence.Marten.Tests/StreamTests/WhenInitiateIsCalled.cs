namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using global::Marten;
using Mu.Communications.Messaging;
using Mu.Modelling.State;
using Mu.Persistence;

[Category("Integration")]
[Explicit]
[ClassDataSource<PostgreSqlDatabase>(Shared = SharedType.PerAssembly)]
public sealed class WhenInitiateIsCalled(PostgreSqlDatabase database)
{
    [Test]
    public async Task GivenExistingStreamThenRejectsDuplicateAndPreservesOriginalFact()
    {
        // Arrange
        const int identity = 123;
        const ulong firstRevision = 1;
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, int>(documents, Account.Category, Account.FactTypes);
        var original = new Account.Credited(10);
        DateTimeOffset committed = await subject.Initiate([original], identity, CancellationToken.None);

        // Act
        _ = await Assert.ThrowsAsync<StreamConcurrencyException>(() => subject.Initiate([new Account.Credited(20)], identity, CancellationToken.None));
        Event result = await Assert.That(await subject.Find(new(Identity: identity), CancellationToken.None)).HasSingleItem();

        // Assert
        var persisted = (Event<Account.Credited, int>)result;
        _ = await Assert.That(persisted.Origin).IsEqualTo(new Reference<int>(identity, firstRevision));
        _ = await Assert.That(persisted.Fact).IsEqualTo(original);
        _ = await Assert.That(persisted.Ledger.Causation).IsEqualTo(original.Identity);
        _ = await Assert.That(persisted.CommittedAt).IsEqualTo(committed);
    }
}