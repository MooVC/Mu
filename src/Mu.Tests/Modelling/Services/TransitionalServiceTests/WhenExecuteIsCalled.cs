namespace Mu.Modelling.Services.TransitionalServiceTests;

using Mu.Modelling.State;
using Mu.Persistence;
using Mu.Testing;

public sealed class WhenExecuteIsCalled
{
    [Test]
    public async Task GivenNullUseCaseThenIdentifiesTheArgument()
    {
        // Arrange
        var subject = new TransitionalService<TestData.TestAggregate, Guid, TestData.TestTransitional>(
            Substitute.For<IRoot<TestData.TestAggregate, TestData.TestTransitional>>(),
            Substitute.For<IWriteStore<TestData.TestAggregate, Guid>>());

        TestData.TestTransitional useCase = default!;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => subject.Execute(useCase, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(nameof(useCase));
        _ = await Assert.That(error!.Message).StartsWith(TransitionalService_Resources.ExecuteUseCaseRequired);
    }

    [Test]
    public async Task GivenCanceledTokenThenReportsCancellation()
    {
        // Arrange
        var subject = new TransitionalService<TestData.TestAggregate, Guid, TestData.TestTransitional>(
            Substitute.For<IRoot<TestData.TestAggregate, TestData.TestTransitional>>(),
            Substitute.For<IWriteStore<TestData.TestAggregate, Guid>>());

        var useCase = new TestData.TestTransitional(TestData.CreateReference());
        var token = new CancellationToken(canceled: true);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => subject.Execute(useCase, token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenAggregateExistsAndRootSucceedsThenReturnsTheRevisionFromTheStore(bool versioned)
    {
        // Arrange
        using var source = new CancellationTokenSource();
        Reference<Guid> target = TestData.CreateReference(revision: 2);
        var useCase = new TestData.TestTransitional(target);
        IRoot<TestData.TestAggregate, TestData.TestTransitional> root = Substitute.For<IRoot<TestData.TestAggregate, TestData.TestTransitional>>();
        IWriteStore<TestData.TestAggregate, Guid> store = Substitute.For<IWriteStore<TestData.TestAggregate, Guid>>();

        TestData.TestAggregate existing = versioned
            ? TestData.CreateAggregateWithChanges(TestData.CreateRevision(target.Revision))
            : TestData.CreateAggregate();

        TestData.TestAggregate updated = TestData.CreateAggregateWithChanges(existing.Revision, new TestData.TestFact());
        var committed = new Revision(TestData.CommittedAt, target.Revision + 1);

        _ = store
            .Get(target.Identity, target.Revision, source.Token)
            .Returns(Task.FromResult<TestData.TestAggregate?>(existing));

        _ = root
            .Apply(existing, useCase, source.Token)
            .Returns(Task.FromResult<Result<TestData.TestAggregate>>(updated));

        _ = store
            .Save(updated, target.Identity, source.Token)
            .Returns(Task.FromResult(committed));

        var subject = new TransitionalService<TestData.TestAggregate, Guid, TestData.TestTransitional>(root, store);

        // Act
        Result<Revision> result = await subject.Execute(useCase, source.Token);

        // Assert
        _ = await Assert.That(result.Value).IsEqualTo(committed);
        _ = await store.Received(1).Save(updated, target.Identity, source.Token);
    }

    [Test]
    public async Task GivenAggregateDoesNotExistThenReturnsFailureAndDoesNotApplyRoot()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        Reference<Guid> target = TestData.CreateReference();
        var useCase = new TestData.TestTransitional(target);
        IRoot<TestData.TestAggregate, TestData.TestTransitional> root = Substitute.For<IRoot<TestData.TestAggregate, TestData.TestTransitional>>();
        IWriteStore<TestData.TestAggregate, Guid> store = Substitute.For<IWriteStore<TestData.TestAggregate, Guid>>();

        _ = store
            .Get(target.Identity, target.Revision, source.Token)
            .Returns(Task.FromResult<TestData.TestAggregate?>(null));

        var subject = new TransitionalService<TestData.TestAggregate, Guid, TestData.TestTransitional>(root, store);

        // Act
        Result<Revision> result = await subject.Execute(useCase, source.Token);

        // Assert
        _ = await Assert.That(result.IsSuccessful).IsFalse();
        _ = await Assert.That(result.Failures.Single().ErrorMessage).IsEqualTo($"`{typeof(TestData.TestAggregate)}` `{target}` does not exist.");
        await root.DidNotReceive().Apply(Arg.Any<TestData.TestAggregate>(), Arg.Any<TestData.TestTransitional>(), Arg.Any<CancellationToken>());
        _ = await store.DidNotReceive().Save(Arg.Any<TestData.TestAggregate>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GivenRootReturnsFailureThenDoesNotSave()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        Reference<Guid> target = TestData.CreateReference();
        var useCase = new TestData.TestTransitional(target);
        IRoot<TestData.TestAggregate, TestData.TestTransitional> root = Substitute.For<IRoot<TestData.TestAggregate, TestData.TestTransitional>>();
        IWriteStore<TestData.TestAggregate, Guid> store = Substitute.For<IWriteStore<TestData.TestAggregate, Guid>>();
        TestData.TestAggregate existing = TestData.CreateAggregateWithChanges(TestData.CreateRevision(target.Revision));
        Result<TestData.TestAggregate> failure = TestData.CreateFailure();

        _ = store
            .Get(target.Identity, target.Revision, source.Token)
            .Returns(Task.FromResult<TestData.TestAggregate?>(existing));

        _ = root
            .Apply(existing, useCase, source.Token)
            .Returns(Task.FromResult(failure));

        var subject = new TransitionalService<TestData.TestAggregate, Guid, TestData.TestTransitional>(root, store);

        // Act
        Result<Revision> result = await subject.Execute(useCase, source.Token);

        // Assert
        _ = await Assert.That(result.Failures).IsEquivalentTo(failure.Failures);
        _ = await store.DidNotReceive().Save(Arg.Any<TestData.TestAggregate>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }
}