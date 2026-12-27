namespace Mu.Communications.Messaging.EventTests;

using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using Mu.Testing;

public sealed class WhenFromFactIsCalled
{
    [Test]
    public async Task GivenNonPublicFactThenRestoresTheConcreteEventAndItsMetadata()
    {
        // Arrange
        Fact fact = new PrivateFact();
        Reference<Guid> origin = TestData.CreateReference();

        // Act
        Event result = Event.FromFact(TestData.CommittedAt, fact, origin);

        // Assert
        _ = await Assert.That(result).IsTypeOf<Event<PrivateFact, Guid>>();
        _ = await Assert.That(((Event<PrivateFact, Guid>)result).Origin).IsEqualTo(origin);
        _ = await Assert.That(result.Fact).IsSameReferenceAs(fact);
        _ = await Assert.That(result.CommittedAt).IsEqualTo(TestData.CommittedAt);
        _ = await Assert.That(result.PreparedAt).IsEqualTo(TestData.CommittedAt);
        _ = await Assert.That(result.Revision).IsEqualTo(new Revision(TestData.CommittedAt, origin.Revision));
        _ = await Assert.That(result.Ledger.Causation).IsEqualTo(fact.Identity);
        _ = await Assert.That(result.Ledger.Correlation).IsEqualTo(fact.Identity);
    }

    [Test]
    public async Task GivenNullFactThenIdentifiesTheMissingArgument()
    {
        // Arrange
        Fact fact = default!;

        // Act
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() =>
            Event.FromFact(TestData.CommittedAt, fact, TestData.CreateReference()));

        // Assert
        _ = await Assert.That(exception.ParamName).IsEqualTo(nameof(fact));
    }

    [Test]
    public async Task GivenSameFactWithDifferentIdentityTypesThenConstructsDistinctEventTypes()
    {
        // Arrange
        var fact = new TestData.TestFact();
        var origin = new Reference<int>(TestData.DefaultValue, TestData.FactValue);

        // Act
        Event first = Event.FromFact(TestData.CommittedAt, fact, TestData.CreateReference());
        Event second = Event.FromFact(TestData.CommittedAt, fact, origin);

        // Assert
        _ = await Assert.That(first).IsTypeOf<Event<TestData.TestFact, Guid>>();
        _ = await Assert.That(second).IsTypeOf<Event<TestData.TestFact, int>>();
        _ = await Assert.That(((Event<TestData.TestFact, int>)second).Origin).IsEqualTo(origin);
    }

    private sealed record PrivateFact : Fact<TestData.TestAggregate>;
}