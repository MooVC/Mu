namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using global::Marten;
using JasperFx.Events;

internal static class TestStream
{
    internal static Stream<Account, Guid> Create(out IDocumentStore documents, IReadOnlyDictionary<string, Type>? facts = default)
    {
        documents = CreateStore();
        var subject = new Stream<Account, Guid>(documents, Account.Category, facts ?? Account.FactTypes);
        documents.ClearReceivedCalls();

        return subject;
    }

    internal static IDocumentStore CreateStore(StreamIdentity identity = StreamIdentity.AsString)
    {
        IDocumentStore store = Substitute.For<IDocumentStore>();
        _ = store.Options.Events.StreamIdentity.Returns(identity);

        return store;
    }
}