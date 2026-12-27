namespace Mu.Modelling.Services.TransitionalServiceTests;

using Mu.Persistence;
using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("root")]
    [Arguments("store")]
    public async Task GivenMissingDependencyThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        IRoot<TestData.TestAggregate, TestData.TestTransitional> root = missing == nameof(root)
            ? default!
            : Substitute.For<IRoot<TestData.TestAggregate, TestData.TestTransitional>>();

        IWriteStore<TestData.TestAggregate, Guid> store = missing == nameof(store)
            ? default!
            : Substitute.For<IWriteStore<TestData.TestAggregate, Guid>>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = new TransitionalService<TestData.TestAggregate, Guid, TestData.TestTransitional>(root, store));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}