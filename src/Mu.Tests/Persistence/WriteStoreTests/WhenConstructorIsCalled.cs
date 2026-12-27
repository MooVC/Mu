namespace Mu.Persistence.WriteStoreTests;

using Mu.Modelling.Services;
using Mu.Testing;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments("stream")]
    [Arguments("transform")]
    public async Task GivenMissingDependencyThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        IStream<Guid> stream = missing == nameof(stream) ? default! : Substitute.For<IStream<Guid>>();
        ITransform<TestData.TestAggregate> transform = missing == nameof(transform) ? default! : Substitute.For<ITransform<TestData.TestAggregate>>();

        string expected = missing == nameof(stream)
            ? WriteStore_Resources.ConstructorStreamRequired
            : WriteStore_Resources.ConstructorTransformRequired;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = new WriteStore<TestData.TestAggregate, Guid>(stream, transform));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error.Message).StartsWith(expected);
    }
}