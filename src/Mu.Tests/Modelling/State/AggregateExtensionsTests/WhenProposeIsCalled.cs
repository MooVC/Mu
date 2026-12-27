namespace Mu.Modelling.State.AggregateExtensionsTests;

using Mu.Modelling.Services;
using Mu.Testing;

public sealed class WhenProposeIsCalled
{
    [Test]
    public async Task GivenFactThenAppendsPropositionAndAppliesTransforms()
    {
        // Arrange
        TestData.TestAggregate aggregate = TestData.CreateAggregate();
        var fact = new TestData.TestFact();
        var transform = new TestData.TestTransform();

        // Act
        TestData.TestAggregate result = aggregate.Propose(fact, transform);

        // Assert
        _ = await Assert.That(result.Propositions).IsEquivalentTo(new[] { fact });
        _ = await Assert.That(result.Value).IsEqualTo(aggregate.Value + fact.Value);
        _ = await Assert.That(transform.Facts).IsEquivalentTo(new[] { fact });
        _ = await Assert.That(aggregate.Propositions).IsEmpty();
    }

    [Test]
    [Arguments("aggregate")]
    [Arguments("fact")]
    [Arguments("transforms")]
    public async Task GivenMissingInputThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        TestData.TestAggregate aggregate = missing == nameof(aggregate) ? default! : TestData.CreateAggregate();
        TestData.TestFact fact = missing == nameof(fact) ? default! : new();
        ITransform<TestData.TestAggregate, TestData.TestFact>[] transforms = missing == nameof(transforms) ? default! : [];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = aggregate.Propose(fact, transforms));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}