namespace Mu.Communications.Messaging.EventTests;

using System.Collections.Immutable;
using Light.GuardClauses.Exceptions;
using Mu.Modelling.Behavior;
using Mu.Testing;

public sealed class WhenFromFactsIsCalled
{
    [Test]
    public async Task GivenMixedBatchThenPreservesEachIdentityAndAssignsConsecutiveRevisions()
    {
        // Arrange
        const ulong revision = 7;
        var first = new TestData.TestFact();
        var last = new TestData.AlternateFact();

        // Act
        ImmutableArray<Event> events = Event.FromFacts(TestData.CommittedAt, [first, last], TestData.Identity, revision);

        // Assert
        _ = await Assert.That(events.Length).IsEqualTo(2);
        _ = await Assert.That(events[0].Fact).IsSameReferenceAs(first);
        _ = await Assert.That(events[1].Fact).IsSameReferenceAs(last);
        _ = await Assert.That(events.All(item => item.CommittedAt == TestData.CommittedAt)).IsTrue();
        _ = await Assert.That(((Event<TestData.TestFact, Guid>)events[0]).Origin).IsEqualTo(TestData.CreateReference(revision: revision + 1));
        _ = await Assert.That(((Event<TestData.AlternateFact, Guid>)events[1]).Origin).IsEqualTo(TestData.CreateReference(revision: revision + 2));
    }

    [Test]
    [Arguments("facts")]
    [Arguments("fact")]
    public async Task GivenMissingBatchOrElementThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        IEnumerable<Fact> facts = missing == nameof(facts) ? default! : [new TestData.TestFact(), default!];

        string expected = missing == nameof(facts)
            ? Event_Resources.FromFactsBatchRequired
            : Event_Resources.FactRequired;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            _ = Event.FromFacts(TestData.CommittedAt, facts, TestData.Identity, 0));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error.Message).StartsWith(expected);
    }

    [Test]
    public async Task GivenDefaultIdentityThenIdentifiesTheArgument()
    {
        // Arrange
        Guid identity = Guid.Empty;

        // Act
        ArgumentDefaultException error = Assert.Throws<ArgumentDefaultException>(() =>
            _ = Event.FromFacts(TestData.CommittedAt, [new TestData.TestFact()], identity, 0));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(identity));
        _ = await Assert.That(error.Message).StartsWith(Event_Resources.FromFactsIdentityRequired);
    }

    [Test]
    public void GivenBatchThatOverflowsThenRejectsTheEntireBatch()
    {
        // Arrange
        Fact[] facts = [new TestData.TestFact(), new TestData.AlternateFact()];

        // Act and assert
        _ = Assert.Throws<OverflowException>(() => _ = Event.FromFacts(TestData.CommittedAt, facts, TestData.Identity, ulong.MaxValue - 1));
    }
}