namespace Mu.Persistence.InMemoryStreamTests;

using System.Collections.Immutable;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;
using Mu.Modelling.Behavior;
using Mu.Testing;

public sealed partial class WhenDeliverIsCalled
{
    [Test]
    public async Task GivenMixedBatchesCommittedBeforeRegistrationThenEachPolicyReadsTheOriginalEventsInOrder()
    {
        // Arrange
        var first = new TestData.TestFact(TestData.Correlation, TestData.ProposedAt);
        var second = new TestData.AlternateFact();
        var third = new ChildFact(TestData.DefaultValue);
        var fourth = new TestData.TestFact(TestData.AlternateValue);
        DateTimeOffset initial = await _stream.Initiate([first, second], TestData.Identity, CancellationToken.None);
        _ = await _stream.Initiate([new OtherFact()], TestData.AlternateIdentity, CancellationToken.None);
        DateTimeOffset appended = await _stream.Append([third, fourth], TestData.Identity, new(initial, 2), CancellationToken.None);
        ImmutableArray<Event> history = await _stream.Find(new(Identity: TestData.Identity), CancellationToken.None);

        // Act
        var aggregate = new Subscription(_subscription.Name, typeof(Fact<TestData.TestAggregate>));
        List<Event> all = await Drain(aggregate);
        List<Event> typed = await Drain(_subscription);
        List<Event> resumed = await Drain(new Subscription(aggregate.Name, aggregate.Fact));
        List<Event> independent = await Drain(new Subscription("billing", aggregate.Fact));
        List<Event> other = await Drain(new Subscription(aggregate.Name, typeof(Fact<OtherAggregate>)));

        // Assert
        _ = await Assert.That(all.SequenceEqual(history, ReferenceEqualityComparer.Instance)).IsTrue();
        _ = await Assert.That(all.Select(message => message.Fact).SequenceEqual([first, second, third, fourth])).IsTrue();
        _ = await Assert.That(all.Select(message => message.CommittedAt).SequenceEqual([initial, initial, appended, appended])).IsTrue();
        _ = await Assert.That(all.Select(message => message.Revision.Number).SequenceEqual([1UL, 2UL, 3UL, 4UL])).IsTrue();
        _ = await Assert.That(all.All(message => message.Ledger.Causation == message.Fact.Identity)).IsTrue();
        _ = await Assert.That(((Event<TestData.TestFact, Guid>)all[0]).Origin).IsEqualTo(TestData.CreateReference(revision: 1));
        _ = await Assert.That(((Event<TestData.TestFact, Guid>)all[3]).Origin).IsEqualTo(TestData.CreateReference(revision: 4));
        _ = await Assert.That(typed.SequenceEqual([all[0], all[3]], ReferenceEqualityComparer.Instance)).IsTrue();
        _ = await Assert.That(resumed).IsEmpty();
        _ = await Assert.That(independent.SequenceEqual(all, ReferenceEqualityComparer.Instance)).IsTrue();
        _ = await Assert.That(other.Single().Fact).IsTypeOf<OtherFact>();
    }

    private async Task<List<Event>> Drain(Subscription subscription)
    {
        using var timeout = new CancellationTokenSource(_timeout);
        var observed = new List<Event>();
        DeliveryStatus status;

        do
        {
            status = await _stream.Deliver(subscription, Capture, timeout.Token);
        }
        while (status == DeliveryStatus.Delivered);

        _ = await Assert.That(status).IsEqualTo(DeliveryStatus.Idle);

        return observed;

        Task Capture(Event message, CancellationToken cancellationToken)
        {
            observed.Add(message);

            return Task.CompletedTask;
        }
    }
}