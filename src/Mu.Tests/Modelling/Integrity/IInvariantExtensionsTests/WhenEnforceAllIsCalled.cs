namespace Mu.Modelling.Integrity.IInvariantExtensionsTests;

using System.ComponentModel.DataAnnotations;
using Mu.Testing;

public sealed class WhenEnforceAllIsCalled
{
    [Test]
    [Arguments("invariants")]
    [Arguments("aggregate")]
    [Arguments("intent")]
    [Arguments("invariant")]
    public async Task GivenMissingInputThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        IInvariant<TestData.TestAggregate, TestData.TestMutation> invariant = missing == nameof(invariant) ? default! : new TestData.TestInvariant<TestData.TestMutation>();
        IInvariant<TestData.TestAggregate, TestData.TestMutation>[] invariants = missing == nameof(invariants) ? default! : [invariant];
        TestData.TestAggregate aggregate = missing == nameof(aggregate) ? default! : TestData.CreateAggregate();
        TestData.TestMutation intent = missing == nameof(intent) ? default! : new();

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            invariants.EnforceAll(aggregate, intent, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenCanceledTokenThenReportsCancellation()
    {
        // Arrange
        IInvariant<TestData.TestAggregate, TestData.TestMutation>[] invariants = [];
        var token = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            invariants.EnforceAll(TestData.CreateAggregate(), new TestData.TestMutation(), token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
    }

    [Test]
    public async Task GivenInvariantsThenCollectsAllFailures()
    {
        // Arrange
        ValidationResult first = TestData.CreateFailure();
        ValidationResult second = TestData.CreateFailure(TestData.AlternateFailureMessage);
        var firstInvariant = new TestData.TestInvariant<TestData.TestMutation>(first);
        var secondInvariant = new TestData.TestInvariant<TestData.TestMutation>(second);
        IInvariant<TestData.TestAggregate, TestData.TestMutation>[] invariants = [firstInvariant, secondInvariant];
        TestData.TestAggregate aggregate = TestData.CreateAggregate();
        var mutation = new TestData.TestMutation();

        // Act
        IReadOnlyCollection<ValidationResult> result = await invariants.EnforceAll(aggregate, mutation, CancellationToken.None);

        // Assert
        _ = await Assert.That(result).IsEquivalentTo(new[] { first, second });
        _ = await Assert.That(firstInvariant.Aggregates).IsEquivalentTo(new[] { aggregate });
        _ = await Assert.That(secondInvariant.Mutations).IsEquivalentTo(new[] { mutation });
    }
}