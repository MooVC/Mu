namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using global::Marten;
using JasperFx.Events;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("")]
    [Arguments("  ")]
    public async Task GivenBlankCategoryThenRejectsTheCategory(string category)
    {
        IDocumentStore store = Substitute.For<IDocumentStore>();

        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            _ = new Stream<Account, Guid>(store, category, Account.FactTypes));

        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(category));
    }

    [Test]
    [Arguments("store")]
    [Arguments("category")]
    [Arguments("facts")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        IDocumentStore store = missing == nameof(store) ? default! : Substitute.For<IDocumentStore>();
        string category = missing == nameof(category) ? default! : Account.Category;
        IReadOnlyDictionary<string, Type> facts = missing == nameof(facts) ? default! : Account.FactTypes;

        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = new Stream<Account, Guid>(store, category, facts));

        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenGuidStreamKeysThenRejectsTheIncompatibleStore()
    {
        IDocumentStore documents = Substitute.For<IDocumentStore>();
        _ = documents.Options.Events.StreamIdentity.Returns(StreamIdentity.AsGuid);

        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            _ = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes));

        _ = await Assert.That(error.ParamName).IsEqualTo("store");
    }

    [Test]
    [Arguments(typeof(Account.Credited))]
    [Arguments(typeof(Account))]
    public async Task GivenAmbiguousOrUnrelatedFactTypesThenRejectsTheMapping(Type other)
    {
        IDocumentStore documents = Substitute.For<IDocumentStore>();
        _ = documents.Options.Events.StreamIdentity.Returns(StreamIdentity.AsString);

        var aliases = new Dictionary<string, Type>
        {
            ["credit"] = typeof(Account.Credited),
            ["other"] = other,
        };

        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            _ = new Stream<Account, Guid>(documents, Account.Category, aliases));

        _ = await Assert.That(error.ParamName).IsEqualTo("facts");
    }
}