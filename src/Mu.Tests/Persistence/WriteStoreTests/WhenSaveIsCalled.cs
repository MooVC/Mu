namespace Mu.Persistence.WriteStoreTests;

using System.Collections.Immutable;
using Light.GuardClauses.Exceptions;
using Mu.Communications.Messaging;
using Mu.Modelling.Services;
using Mu.Modelling.State;
using Mu.Testing;

public sealed class WhenSaveIsCalled
{
    private const ulong FirstRevision = 1;
    private const ulong SecondRevision = 2;

    private readonly CreationalService<TestData.TestAggregate, Guid, TestData.TestCreational> _create;
    private readonly IWriteStore<TestData.TestAggregate, Guid> _store;
    private readonly InMemoryStream<Guid> _stream = new();
    private readonly TestData.TestTransform _transform = new();
    private readonly TransitionalService<TestData.TestAggregate, Guid, TestData.TestTransitional> _transition;

    public WhenSaveIsCalled()
    {
        var creation = new Root<TestData.TestAggregate, TestData.TestFact, TestData.TestCreational>([], [_transform]);
        var transition = new Root<TestData.TestAggregate, TestData.TestFact, TestData.TestTransitional>([], [_transform]);
        var replay = new Transform<TestData.TestAggregate, TestData.TestFact>([_transform]);

        _store = new WriteStore<TestData.TestAggregate, Guid>(_stream, replay);
        _create = new CreationalService<TestData.TestAggregate, Guid, TestData.TestCreational>(new GuidAllocator(), creation, _store);
        _transition = new TransitionalService<TestData.TestAggregate, Guid, TestData.TestTransitional>(transition, _store);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenBatchOfFactsThenReturnsTheLastCommittedRevision(bool append)
    {
        // Arrange
        TestData.TestAggregate aggregate = TestData.CreateAggregate();

        if (append)
        {
            _ = await _store.Save(aggregate.Propose(new TestData.TestFact(), _transform), TestData.Identity, CancellationToken.None);
            aggregate = (await _store.Get(TestData.Identity, ulong.MaxValue, CancellationToken.None))!;
        }

        TestData.TestAggregate proposed = aggregate
            .Propose(new TestData.TestFact(), _transform)
            .Propose(new TestData.TestFact(TestData.AlternateValue), _transform);

        // Act
        Revision result = await _store.Save(proposed, TestData.Identity, CancellationToken.None);
        ImmutableArray<Event> events = await _stream.Find(new(Identity: TestData.Identity), CancellationToken.None);
        var last = (Event<TestData.TestFact, Guid>)events[^1];

        // Assert
        _ = await Assert.That(events.Length).IsEqualTo(append ? 3 : 2);
        _ = await Assert.That(result.Number).IsEqualTo(last.Origin.Revision);
        _ = await Assert.That(result.InitiatedAt).IsEqualTo(last.CommittedAt);
    }

    [Test]
    public async Task GivenCreatedAggregateWhenTransitionedThenReturnsCommittedRevisionAndPreservesHistory()
    {
        // Arrange
        const int initialValue = TestData.DefaultValue + TestData.FactValue;
        Result<Guid> created = await _create.Execute(new TestData.TestCreational(), CancellationToken.None);
        var target = new Reference<Guid>(created.Value, FirstRevision);
        var change = new TestData.TestTransitional(target, TestData.AlternateValue);

        // Act
        Result<Revision> result = await _transition.Execute(change, CancellationToken.None);
        TestData.TestAggregate? original = await _store.Get(created.Value, FirstRevision, CancellationToken.None);
        TestData.TestAggregate? current = await _store.Get(created.Value, ulong.MaxValue, CancellationToken.None);
        ImmutableArray<Event> events = await _stream.Find(new(Identity: created.Value), CancellationToken.None);

        // Assert
        _ = await Assert.That(events.Length).IsEqualTo(2);
        _ = await Assert.That(result.IsSuccessful).IsTrue();
        _ = await Assert.That(result.Value.Number).IsEqualTo(SecondRevision);
        _ = await Assert.That(result.Value.InitiatedAt).IsEqualTo(events[^1].CommittedAt);
        _ = await Assert.That(original!.Value).IsEqualTo(initialValue);
        _ = await Assert.That(original.Revision.Number).IsEqualTo(FirstRevision);
        _ = await Assert.That(current!.Value).IsEqualTo(initialValue + change.Value);
        _ = await Assert.That(current.Revision).IsEqualTo(result.Value);
        _ = await Assert.That(current.Propositions).IsEmpty();
    }

    [Test]
    public async Task GivenDefaultIdentityWithChangesThenRejectsTheWriteBeforeCallingTheStream()
    {
        // Arrange
        Guid identity = Guid.Empty;
        IStream<Guid> stream = Substitute.For<IStream<Guid>>();
        var subject = new WriteStore<TestData.TestAggregate, Guid>(stream, Substitute.For<ITransform<TestData.TestAggregate>>());
        TestData.TestAggregate proposed = TestData.CreateAggregate().Propose(new TestData.TestFact(), _transform);

        // Act
        ArgumentDefaultException? error = await Assert.ThrowsAsync<ArgumentDefaultException>(() =>
            subject.Save(proposed, identity, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(identity));
        _ = await Assert.That(error!.Message).StartsWith(WriteStore_Resources.SaveIdentityRequired);
        _ = await Assert.That(stream.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task GivenDuplicateCreationThenPreservesTheFirstCommitAndReportsAConflict()
    {
        // Arrange
        TestData.TestAggregate created = TestData.CreateAggregate().Propose(new TestData.TestFact(), _transform);
        Revision committed = await _store.Save(created, TestData.Identity, CancellationToken.None);

        // Act
        _ = await Assert.ThrowsAsync<StreamConcurrencyException>(() => _store.Save(created, TestData.Identity, CancellationToken.None));
        TestData.TestAggregate? current = await _store.Get(TestData.Identity, ulong.MaxValue, CancellationToken.None);

        // Assert
        _ = await Assert.That(current!.Revision).IsEqualTo(committed);
        _ = await Assert.That(current.Value).IsEqualTo(created.Value);
    }

    [Test]
    public async Task GivenFutureTargetThenTransitionFailsWithoutAppending()
    {
        // Arrange
        Result<Guid> created = await _create.Execute(new TestData.TestCreational(), CancellationToken.None);
        var target = new Reference<Guid>(created.Value, SecondRevision);
        var change = new TestData.TestTransitional(target);

        // Act
        Result<Revision> result = await _transition.Execute(change, CancellationToken.None);
        ImmutableArray<Event> events = await _stream.Find(new(Identity: created.Value), CancellationToken.None);

        // Assert
        _ = await Assert.That(result.IsSuccessful).IsFalse();
        _ = await Assert.That(events).HasSingleItem();
    }

    [Test]
    public async Task GivenMultiplePropositionsWhenReplayedBeyondTheLastEventThenAppendsFromTheActualRevision()
    {
        // Arrange
        const ulong thirdRevision = 3;

        TestData.TestAggregate proposed = TestData.CreateAggregate()
            .Propose(new TestData.TestFact(), _transform)
            .Propose(new TestData.TestFact(TestData.AlternateValue), _transform);

        Revision initial = await _store.Save(proposed, TestData.Identity, CancellationToken.None);

        // Act
        TestData.TestAggregate? replayed = await _store.Get(TestData.Identity, ulong.MaxValue, CancellationToken.None);
        TestData.TestAggregate changed = replayed!.Propose(new TestData.TestFact(), _transform);
        Revision appended = await _store.Save(changed, TestData.Identity, CancellationToken.None);
        TestData.TestAggregate? current = await _store.Get(TestData.Identity, ulong.MaxValue, CancellationToken.None);

        // Assert
        _ = await Assert.That(replayed!.Revision.Number).IsEqualTo(SecondRevision);
        _ = await Assert.That(replayed.Revision).IsEqualTo(initial);
        _ = await Assert.That(replayed.Value).IsEqualTo(proposed.Value);
        _ = await Assert.That(current!.Revision.Number).IsEqualTo(thirdRevision);
        _ = await Assert.That(current.Revision).IsEqualTo(appended);
        _ = await Assert.That(current.Value).IsEqualTo(proposed.Value + TestData.FactValue);
    }

    [Test]
    public async Task GivenNullAggregateThenIdentifiesTheArgumentWithoutWriting()
    {
        // Arrange
        TestData.TestAggregate aggregate = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _store.Save(aggregate, TestData.Identity, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(aggregate));
        _ = await Assert.That(await _stream.Find(new(), CancellationToken.None)).IsEmpty();
    }

    [Test]
    public async Task GivenNoPropositionsThenPreservesTheExistingRevisionAndStream()
    {
        // Arrange
        TestData.TestAggregate created = TestData.CreateAggregate().Propose(new TestData.TestFact(), _transform);
        Revision committed = await _store.Save(created, TestData.Identity, CancellationToken.None);
        TestData.TestAggregate? unchanged = await _store.Get(TestData.Identity, ulong.MaxValue, CancellationToken.None);

        // Act
        Revision result = await _store.Save(unchanged!, TestData.Identity, CancellationToken.None);
        ImmutableArray<Event> events = await _stream.Find(new(Identity: TestData.Identity), CancellationToken.None);

        // Assert
        _ = await Assert.That(events).HasSingleItem();
        _ = await Assert.That(result).IsEqualTo(committed);
    }

    [Test]
    public async Task GivenStaleTargetThenRejectsTheSecondWriterAndPreservesTheCommittedState()
    {
        // Arrange
        Result<Guid> created = await _create.Execute(new TestData.TestCreational(), CancellationToken.None);
        var target = new Reference<Guid>(created.Value, FirstRevision);
        var first = new TestData.TestTransitional(target, TestData.AlternateValue);
        var stale = new TestData.TestTransitional(target);
        Result<Revision> committed = await _transition.Execute(first, CancellationToken.None);

        // Act
        _ = await Assert.ThrowsAsync<StreamConcurrencyException>(() => _transition.Execute(stale, CancellationToken.None));
        TestData.TestAggregate? current = await _store.Get(created.Value, ulong.MaxValue, CancellationToken.None);
        ImmutableArray<Event> events = await _stream.Find(new(Identity: created.Value), CancellationToken.None);

        // Assert
        _ = await Assert.That(events.Length).IsEqualTo(2);
        _ = await Assert.That(current!.Revision).IsEqualTo(committed.Value);
        _ = await Assert.That(current.Value).IsEqualTo(TestData.DefaultValue + TestData.FactValue + first.Value);
    }
}