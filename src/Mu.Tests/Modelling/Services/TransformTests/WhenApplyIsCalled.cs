namespace Mu.Modelling.Services.TransformTests;

using Mu.Testing;

public sealed class WhenApplyIsCalled
{
    [Test]
    [Arguments("aggregate")]
    [Arguments("fact")]
    public async Task GivenMissingInputThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        var subject = new Transform<TestData.TestAggregate, TestData.TestFact>([]);
        TestData.TestAggregate aggregate = missing == nameof(aggregate) ? default! : TestData.CreateAggregate();
        TestData.TestFact fact = missing == nameof(fact) ? default! : new();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = subject.Apply(aggregate, fact));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenUnexpectedFactTypeThenIdentifiesTheArgument()
    {
        // Arrange
        var subject = new Transform<TestData.TestAggregate, TestData.TestFact>([]);
        var fact = new TestData.AlternateFact();

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => _ = subject.Apply(TestData.CreateAggregate(), fact));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(fact));
    }
}