namespace Mu.Modelling.Services.ITransformExtensionsTests;

using Mu.Modelling.Behavior;
using Mu.Testing;

public sealed class WhenApplyAllIsCalled
{
    [Test]
    public async Task GivenMissingUntypedTransformAndNoFactsThenIdentifiesTheTransform()
    {
        // Arrange
        ITransform transform = default!;
        TestData.TestAggregate aggregate = TestData.CreateAggregate();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = transform.ApplyAll(aggregate));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(transform));
    }

    [Test]
    [Arguments("transforms")]
    [Arguments("aggregate")]
    [Arguments("facts")]
    [Arguments("fact")]
    [Arguments("transform")]
    public async Task GivenMissingUntypedInputThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        ITransform transform = missing == nameof(transform) ? default! : Substitute.For<ITransform>();
        ITransform[] transforms = missing == nameof(transforms) ? default! : [transform];
        TestData.TestAggregate aggregate = missing == nameof(aggregate) ? default! : TestData.CreateAggregate();
        TestData.TestFact fact = missing == nameof(fact) ? default! : new();
        Fact[] facts = missing == nameof(facts) ? default! : [fact];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = transforms.ApplyAll(aggregate, facts));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenMissingAggregateTransformAndNoFactsThenIdentifiesTheTransform()
    {
        // Arrange
        ITransform<TestData.TestAggregate> transform = default!;
        TestData.TestAggregate aggregate = TestData.CreateAggregate();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = transform.ApplyAll(aggregate));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(transform));
    }

    [Test]
    [Arguments("transforms")]
    [Arguments("aggregate")]
    [Arguments("facts")]
    [Arguments("fact")]
    [Arguments("transform")]
    public async Task GivenMissingAggregateInputThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        ITransform<TestData.TestAggregate> transform = missing == nameof(transform) ? default! : Substitute.For<ITransform<TestData.TestAggregate>>();
        ITransform<TestData.TestAggregate>[] transforms = missing == nameof(transforms) ? default! : [transform];
        TestData.TestAggregate aggregate = missing == nameof(aggregate) ? default! : TestData.CreateAggregate();
        TestData.TestFact fact = missing == nameof(fact) ? default! : new();
        Fact[] facts = missing == nameof(facts) ? default! : [fact];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = transforms.ApplyAll(aggregate, facts));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    [Arguments("transforms")]
    [Arguments("aggregate")]
    [Arguments("facts")]
    [Arguments("fact")]
    [Arguments("transform")]
    public async Task GivenMissingTypedInputThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        ITransform<TestData.TestAggregate, TestData.TestFact> transform = missing == nameof(transform) ? default! : new TestData.TestTransform();
        ITransform<TestData.TestAggregate, TestData.TestFact>[] transforms = missing == nameof(transforms) ? default! : [transform];
        TestData.TestAggregate aggregate = missing == nameof(aggregate) ? default! : TestData.CreateAggregate();
        TestData.TestFact fact = missing == nameof(fact) ? default! : new();
        TestData.TestFact[] facts = missing == nameof(facts) ? default! : [fact];

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = transforms.ApplyAll(aggregate, facts));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenMissingTransformAndNoFactsThenIdentifiesTheTransform()
    {
        // Arrange
        ITransform<TestData.TestAggregate, TestData.TestFact> transform = default!;
        TestData.TestAggregate aggregate = TestData.CreateAggregate();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = transform.ApplyAll(aggregate));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(transform));
    }

    [Test]
    public async Task GivenSingleTransformAndFactsThenAppliesEachFact()
    {
        // Arrange
        TestData.TestAggregate aggregate = TestData.CreateAggregate();
        var first = new TestData.TestFact();
        var second = new TestData.TestFact(TestData.AlternateValue);
        var transform = new TestData.TestTransform();

        // Act
        TestData.TestAggregate result = transform.ApplyAll(aggregate, first, second);

        // Assert
        _ = await Assert.That(result.Value).IsEqualTo(aggregate.Value + first.Value + second.Value);
        _ = await Assert.That(transform.Facts).IsEquivalentTo(new[] { first, second });
    }

    [Test]
    public async Task GivenMultipleTransformsAndFactsThenAppliesEveryTransformToEveryFact()
    {
        // Arrange
        TestData.TestAggregate aggregate = TestData.CreateAggregate();
        var fact = new TestData.TestFact();
        var first = new TestData.TestTransform();
        var second = new TestData.TestTransform();
        ITransform<TestData.TestAggregate, TestData.TestFact>[] transforms = [first, second];

        // Act
        TestData.TestAggregate result = transforms.ApplyAll(aggregate, fact);

        // Assert
        _ = await Assert.That(result.Value).IsEqualTo(aggregate.Value + fact.Value + fact.Value);
        _ = await Assert.That(first.Facts).IsEquivalentTo(new[] { fact });
        _ = await Assert.That(second.Facts).IsEquivalentTo(new[] { fact });
    }
}