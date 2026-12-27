namespace Mu.Modelling.Services.ReflectionTransformTests;

using Mu.Testing;

public sealed class WhenApplyIsCalled
{
    [Test]
    [Arguments("aggregate")]
    [Arguments("fact")]
    public async Task GivenMissingInputThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        var subject = new ReflectionTransform<TestData.TestAggregate>(Substitute.For<IServiceProvider>());
        TestData.TestAggregate aggregate = missing == nameof(aggregate) ? default! : TestData.CreateAggregate();
        TestData.TestFact fact = missing == nameof(fact) ? default! : new();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = subject.Apply(aggregate, fact));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}