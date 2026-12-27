namespace Mu.Persistence.InMemoryStreamTests;

using System.Collections.Immutable;
using Mu.Communications.Messaging;
using Mu.Modelling.State;
using Mu.Testing;

public sealed partial class WhenExecuteIsCalled
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

    [Test]
    public async Task GivenConcurrentDuplicatesThenOnlyTheOwnerWritesAndAllCallersReceiveItsResult()
    {
        // Arrange
        const int copies = 8;
        using var timeout = new CancellationTokenSource(_timeout);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var changed = new IdempotencyRequest(_request.Identity, Operation, Scope, "changed");
        Task<Result<int>> owner = _subject.Execute<int>(_request, Write, timeout.Token);

        // Act
        Task<Result<int>>[] waiters = [.. Enumerable.Range(0, copies).Select(_ => _subject.Execute<int>(_request, Write, timeout.Token))];
        Task<Result<int>> conflict = _subject.Execute(changed, Succeed, timeout.Token);
        release.SetResult();
        Result<int>[] results = await Task.WhenAll(waiters.Append(owner));

        // Assert
        _ = await Assert.ThrowsAsync<IdempotencyConflictException>(() => conflict);
        _ = await Assert.That(results.All(result => result.Value == TestData.AlternateValue)).IsTrue();
        _ = await Assert.That(await _subject.Find(new(), timeout.Token)).HasSingleItem();

        async Task<Result<int>> Write(CancellationToken cancellationToken)
        {
            _ = await _subject.Initiate([new TestData.TestFact()], TestData.Identity, cancellationToken);
            await release.Task.WaitAsync(cancellationToken);

            return TestData.AlternateValue;
        }
    }

    [Test]
    public async Task GivenCanceledWaiterThenLeavesTheOwnerAndOtherWaitersRunning()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(_timeout);
        using var source = new CancellationTokenSource();
        var release = new TaskCompletionSource<Result<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<Result<int>> owner = _subject.Execute(_request, token => release.Task.WaitAsync(token), timeout.Token);
        Task<Result<int>> waiter = _subject.Execute(_request, Succeed, source.Token);

        // Act
        await source.CancelAsync();
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => waiter.WaitAsync(timeout.Token));
        Task<Result<int>> other = _subject.Execute(_request, Succeed, timeout.Token);
        release.SetResult(TestData.AlternateValue);

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(source.Token);
        _ = await Assert.That((await owner).Value).IsEqualTo(TestData.AlternateValue);
        _ = await Assert.That((await other).Value).IsEqualTo(TestData.AlternateValue);
    }

    [Test]
    public async Task GivenCancellationWhileWaitingToCommitThenDiscardsTheBatchAndReleasesTheKey()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(_timeout);
        using var source = new CancellationTokenSource();
        using var semaphore = new SemaphoreSlim(1, 1);
        var subject = new InMemoryStream<Guid>(semaphore);
        Task<Result<int>> pending = subject.Execute<int>(_request, Write, source.Token);

        // Act
        await source.CancelAsync();
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => pending.WaitAsync(timeout.Token));
        _ = semaphore.Release();
        Result<int> retry = await subject.Execute(_request, Succeed, timeout.Token);

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(source.Token);
        _ = await Assert.That(retry.Value).IsEqualTo(TestData.DefaultValue);
        _ = await Assert.That(await subject.Find(new(), timeout.Token)).IsEmpty();

        async Task<Result<int>> Write(CancellationToken cancellationToken)
        {
            _ = await subject.Initiate([new TestData.TestFact()], TestData.Identity, cancellationToken);
            await semaphore.WaitAsync(cancellationToken);

            return TestData.AlternateValue;
        }
    }

    [Test]
    public async Task GivenFailedOwnerThenAWaitingCallerCanTakeOver()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(_timeout);
        var release = new TaskCompletionSource<Result<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<Result<int>> owner = _subject.Execute(_request, token => release.Task.WaitAsync(token), timeout.Token);
        Task<Result<int>> waiter = _subject.Execute(_request, Succeed, timeout.Token);

        // Act
        release.SetException(new InvalidOperationException());
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => owner);
        Result<int> completed = await waiter;
        Result<int> replay = await _subject.Execute<int>(_request, _ => throw new InvalidOperationException(), timeout.Token);

        // Assert
        _ = await Assert.That(completed.Value).IsEqualTo(TestData.DefaultValue);
        _ = await Assert.That(replay.Value).IsEqualTo(completed.Value);
    }

    [Test]
    public async Task GivenUnrelatedRequestWhenAWriteIsPendingThenEachSeesItsOwnChangesAndBothCommit()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(_timeout);
        var other = new IdempotencyRequest(_request.Identity, Operation, "other", Fingerprint);
        var staged = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<Result<int>> first = _subject.Execute<int>(_request, Write, timeout.Token);
        await staged.Task.WaitAsync(timeout.Token);

        // Act
        ImmutableArray<Event> outside = await _subject.Find(new(), timeout.Token);
        Result<int> second = await _subject.Execute<int>(other, WriteOther, timeout.Token);
        release.SetResult();
        Result<int> initial = await first;
        ImmutableArray<Event> committed = await _subject.Find(new(), timeout.Token);

        // Assert
        _ = await Assert.That(outside).IsEmpty();
        _ = await Assert.That(second.Value).IsEqualTo(1);
        _ = await Assert.That(initial.Value).IsEqualTo(2);
        _ = await Assert.That(committed.Length).IsEqualTo(3);
        _ = await Assert.That(committed[^1].Revision.Number).IsEqualTo(2UL);

        async Task<Result<int>> Write(CancellationToken cancellationToken)
        {
            DateTimeOffset initial = await _subject.Initiate([new TestData.TestFact()], TestData.Identity, cancellationToken);
            _ = await _subject.Append([new TestData.TestFact()], TestData.Identity, new(initial, 1), cancellationToken);
            staged.SetResult();
            await release.Task.WaitAsync(cancellationToken);

            return (await _subject.Find(new(), cancellationToken)).Length;
        }

        async Task<Result<int>> WriteOther(CancellationToken cancellationToken)
        {
            _ = await _subject.Initiate([new TestData.TestFact()], TestData.AlternateIdentity, cancellationToken);

            return (await _subject.Find(new(), cancellationToken)).Length;
        }
    }

    [Test]
    public async Task GivenConcurrentAppendWhenRevisionChangesThenDiscardsAllPendingStreamsAndTheReceipt()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(_timeout);
        DateTimeOffset created = await _subject.Initiate([new TestData.TestFact()], TestData.Identity, timeout.Token);
        var initial = new Revision(created, 1);
        var staged = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<Result<int>> pending = _subject.Execute<int>(_request, Write, timeout.Token);
        await staged.Task.WaitAsync(timeout.Token);

        // Act
        var winner = new TestData.TestFact(TestData.AlternateValue);
        _ = await _subject.Append([winner], TestData.Identity, initial, timeout.Token);
        release.SetResult();
        _ = await Assert.ThrowsAsync<StreamConcurrencyException>(() => pending);
        Result<int> retry = await _subject.Execute(_request, Succeed, timeout.Token);
        ImmutableArray<Event> committed = await _subject.Find(new(), timeout.Token);

        // Assert
        _ = await Assert.That(retry.Value).IsEqualTo(TestData.DefaultValue);
        _ = await Assert.That(committed.Length).IsEqualTo(2);
        _ = await Assert.That(committed[^1].Fact).IsSameReferenceAs(winner);
        _ = await _subject.Initiate([new TestData.TestFact()], TestData.AlternateIdentity, timeout.Token);

        async Task<Result<int>> Write(CancellationToken cancellationToken)
        {
            _ = await _subject.Initiate([new TestData.TestFact()], TestData.AlternateIdentity, cancellationToken);
            _ = await _subject.Append([new TestData.TestFact()], TestData.Identity, initial, cancellationToken);
            staged.SetResult();
            await release.Task.WaitAsync(cancellationToken);

            return TestData.AlternateValue;
        }
    }

    [Test]
    public async Task GivenNestedRequestOnTheSameStreamThenRejectsReentryAndAllowsRetry()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(_timeout);

        // Act
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _subject.Execute(_request, token => _subject.Execute(_request, Succeed, token), timeout.Token));

        Result<int> retry = await _subject.Execute(_request, Succeed, timeout.Token);

        // Assert
        _ = await Assert.That(retry.Value).IsEqualTo(TestData.DefaultValue);
    }

    [Test]
    public async Task GivenNestedRequestOnAnotherInstanceThenCommitsIndependentlyOfTheOuterRequest()
    {
        // Arrange
        var other = new InMemoryStream<Guid>();

        // Act
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => _subject.Execute<int>(_request, Outer, CancellationToken.None));
        Result<int> replay = await other.Execute(_request, Succeed, CancellationToken.None);

        // Assert
        _ = await Assert.That(replay.Value).IsEqualTo(TestData.AlternateValue);
        _ = await Assert.That(await _subject.Find(new(), CancellationToken.None)).IsEmpty();
        _ = await Assert.That(await other.Find(new(), CancellationToken.None)).HasSingleItem();

        async Task<Result<int>> Outer(CancellationToken cancellationToken)
        {
            _ = await _subject.Initiate([new TestData.TestFact()], TestData.Identity, cancellationToken);
            _ = await other.Execute<int>(_request, Inner, cancellationToken);

            throw new InvalidOperationException();
        }

        async Task<Result<int>> Inner(CancellationToken cancellationToken)
        {
            _ = await other.Initiate([new TestData.TestFact()], TestData.Identity, cancellationToken);

            return TestData.AlternateValue;
        }
    }

    [Test]
    public async Task GivenAWriteStillQueuedWhenTheCallbackReturnsThenExcludesItFromTheCommit()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(_timeout);
        using var semaphore = new SemaphoreSlim(1, 1);
        var subject = new InMemoryStream<Guid>(semaphore);
        Task queued = Task.CompletedTask;
        Task<Result<int>> owner = subject.Execute<int>(_request, StartChild, timeout.Token);

        // Act
        _ = semaphore.Release();
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => queued);
        Result<int> result = await owner;

        // Assert
        _ = await Assert.That(result.Value).IsEqualTo(TestData.DefaultValue);
        _ = await Assert.That(await subject.Find(new(), timeout.Token)).IsEmpty();

        async Task<Result<int>> StartChild(CancellationToken cancellationToken)
        {
            await semaphore.WaitAsync(cancellationToken);
            queued = subject.Initiate([new TestData.TestFact()], TestData.Identity, cancellationToken);

            return TestData.DefaultValue;
        }
    }

    [Test]
    public async Task GivenChildTaskThatOutlivesTheRequestThenRejectsItsLateWrite()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(_timeout);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task child = Task.CompletedTask;
        _ = await _subject.Execute(_request, StartChild, timeout.Token);

        // Act
        release.SetResult();
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => child);

        // Assert
        _ = await Assert.That(await _subject.Find(new(), timeout.Token)).IsEmpty();

        Task<Result<int>> StartChild(CancellationToken cancellationToken)
        {
            child = WriteLater(cancellationToken);

            return Succeed(cancellationToken);
        }

        async Task WriteLater(CancellationToken cancellationToken)
        {
            await release.Task.WaitAsync(cancellationToken);
            _ = await _subject.Initiate([new TestData.TestFact()], TestData.Identity, cancellationToken);
        }
    }
}