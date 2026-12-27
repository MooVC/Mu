namespace Mu.Infrastructure.Persistence.Marten.Composition.ContainerExtensionsTests.Guards;

using global::Marten;
using JasperFx.Events;
using SimpleInjector;

public sealed class WhenRegisterMartenIsCalled
{
    [Test]
    [Arguments("container")]
    [Arguments("store")]
    [Arguments("category")]
    [Arguments("facts")]
    public async Task GivenMissingArgumentThenRejectsItBeforeRegisteringTheStore(string missing)
    {
        // Arrange
        using var available = new Container();
        Container container = missing == nameof(container) ? default! : available;
        IDocumentStore documents = Substitute.For<IDocumentStore>();
        _ = documents.Options.Events.StreamIdentity.Returns(StreamIdentity.AsString);
        IDocumentStore store = missing == nameof(store) ? default! : documents;
        string category = missing == nameof(category) ? default! : Account.Category;
        IReadOnlyDictionary<string, Type> facts = missing == nameof(facts) ? default! : Account.FactTypes;
        int registrations = available.GetCurrentRegistrations().Length;

        string expected = missing switch
        {
            nameof(container) => ContainerExtensions_Resources.RegisterMartenContainerRequired,
            nameof(store) => Stream_Resources.ConstructorStoreRequired,
            nameof(category) => Keys_Resources.ConstructorCategoryRequired,
            _ => Stream_Resources.ConstructorFactTypesRequired,
        };

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            container.RegisterMarten<Account, Guid>(store, category, facts));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error.Message).StartsWith(expected);
        _ = await Assert.That(available.GetCurrentRegistrations().Length).IsEqualTo(registrations);
    }
}