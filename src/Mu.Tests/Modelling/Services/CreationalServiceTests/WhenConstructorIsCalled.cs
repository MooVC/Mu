namespace Mu.Modelling.Services.CreationalServiceTests;

using Mu.Persistence;
using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("allocator")]
    [Arguments("root")]
    [Arguments("store")]
    public async Task GivenMissingDependencyThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        IAllocator<Guid> allocator = missing == nameof(allocator) ? default! : new TestData.TestAllocator();

        IRoot<TestData.TestAggregate, TestData.TestCreational> root = missing == nameof(root)
            ? default!
            : Substitute.For<IRoot<TestData.TestAggregate, TestData.TestCreational>>();

        IWriteStore<TestData.TestAggregate, Guid> store = missing == nameof(store)
            ? default!
            : Substitute.For<IWriteStore<TestData.TestAggregate, Guid>>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = new CreationalService<TestData.TestAggregate, Guid, TestData.TestCreational>(allocator, root, store));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}