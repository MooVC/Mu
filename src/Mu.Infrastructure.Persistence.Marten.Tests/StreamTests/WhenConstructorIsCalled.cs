namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using global::Marten;
using JasperFx.Events;
using Light.GuardClauses.Exceptions;
using Mu.Modelling.Behavior;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments("  ", typeof(WhiteSpaceStringException))]
    public async Task GivenBlankCategoryThenRejectsTheCategory(string category, Type expected)
    {
        // Arrange
        IDocumentStore store = TestStream.CreateStore();

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            _ = new Stream<Account, Guid>(store, category, Account.FactTypes));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(category));
    }

    [Test]
    [Arguments("store")]
    [Arguments("category")]
    [Arguments("facts")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        IDocumentStore store = missing == nameof(store) ? default! : TestStream.CreateStore();
        string category = missing == nameof(category) ? default! : Account.Category;
        IReadOnlyDictionary<string, Type> facts = missing == nameof(facts) ? default! : Account.FactTypes;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = new Stream<Account, Guid>(store, category, facts));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenGuidStreamKeysThenRejectsTheIncompatibleStore()
    {
        // Arrange
        IDocumentStore store = TestStream.CreateStore(StreamIdentity.AsGuid);

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            _ = new Stream<Account, Guid>(store, Account.Category, Account.FactTypes));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(store));
    }

    [Test]
    [Arguments(typeof(Account.Credited))]
    [Arguments(typeof(Account))]
    [Arguments(typeof(Fact<Account>))]
    [Arguments(typeof(OpenFact<>))]
    public async Task GivenDuplicateOrInvalidFactTypesThenRejectsTheMapping(Type other)
    {
        // Arrange
        IDocumentStore store = TestStream.CreateStore();

        var facts = new Dictionary<string, Type>
        {
            ["credit"] = typeof(Account.Credited),
            ["other"] = other,
        };

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            _ = new Stream<Account, Guid>(store, Account.Category, facts));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(facts));
    }

    [Test]
    [Arguments(default)]
    [Arguments("")]
    [Arguments(" ")]
    public async Task GivenEmptyMappingOrBlankAliasThenRejectsTheMapping(string? alias)
    {
        // Arrange
        IDocumentStore store = TestStream.CreateStore();
        var facts = new Dictionary<string, Type>();

        if (alias is not null)
        {
            facts.Add(alias, typeof(Account.Credited));
        }

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            _ = new Stream<Account, Guid>(store, Account.Category, facts));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(facts));
    }

    private sealed record OpenFact<T>(T Value) : Fact<Account>;
}