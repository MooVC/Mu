namespace Mu.Persistence.InMemoryStreamTests;

using System.Collections.Immutable;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;
using Mu.Modelling.Behavior;
using Mu.Testing;

public sealed partial class WhenDeliverIsCalled
{
    [Test]
    public async Task GivenPolicyTimeoutWithoutCallerCancellationThenCountsTheFailedAttempt()
    {
        // Arrange
        var subscription = new Subscription(_subscription.Name, _subscription.Fact, maxAttempts: 2, retryDelay: TimeSpan.Zero);
        _ = await _stream.Initiate([new TestData.TestFact()], TestData.Identity, CancellationToken.None);

        // Act
        DeliveryStatus first = await _stream.Deliver(subscription, Timeout, CancellationToken.None);
        DeliveryStatus last = await _stream.Deliver(subscription, Timeout, CancellationToken.None);

        // Assert
        _ = await Assert.That(first).IsEqualTo(DeliveryStatus.Retrying);
        _ = await Assert.That(last).IsEqualTo(DeliveryStatus.DeadLettered);
        DeadLetter letter = (await _stream.GetDeadLetters(subscription, CancellationToken.None)).Single();
        _ = await Assert.That(letter.Error).IsEqualTo(typeof(OperationCanceledException).FullName);
        _ = await Assert.That(letter.Attempts).IsEqualTo(subscription.MaxAttempts);

        static Task Timeout(Event message, CancellationToken cancellationToken)
        {
            throw new OperationCanceledException(new CancellationToken(canceled: true));
        }
    }

    [Test]
    public async Task GivenCancellationWhileWaitingToCommitThenLeavesTheEventPending()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(_timeout);
        using var source = new CancellationTokenSource();
        using var semaphore = new SemaphoreSlim(1, 1);
        var stream = new InMemoryStream<Guid>(semaphore);
        _ = await stream.Initiate([new TestData.TestFact()], TestData.Identity, timeout.Token);
        Task<DeliveryStatus> pending = stream.Deliver(_subscription, Write, source.Token);

        // Act
        await source.CancelAsync();
        _ = semaphore.Release();
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() => pending.WaitAsync(timeout.Token));
        DeliveryStatus retry = await stream.Deliver(_subscription, Acknowledge, timeout.Token);

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(source.Token);
        _ = await Assert.That(retry).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(await stream.Find(new(), timeout.Token)).HasSingleItem();

        async Task Write(Event message, CancellationToken cancellationToken)
        {
            _ = await stream.Initiate([new TestData.AlternateFact()], TestData.AlternateIdentity, cancellationToken);
            await semaphore.WaitAsync(cancellationToken);
        }
    }

    [Test]
    public async Task GivenOverlappingChangesInOnePolicyThenNeverOverwritesAnEarlierWrite()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(_timeout);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = await _stream.Initiate([new TestData.TestFact()], TestData.Identity, timeout.Token);
        StreamConcurrencyException? conflict = null;

        // Act
        DeliveryStatus status = await _stream.Deliver(_subscription, Policy, timeout.Token);

        // Assert
        _ = await Assert.That(conflict?.Message).IsEqualTo(InMemoryStream_Resources.ExecuteConcurrentChangesInvalid);
        _ = await Assert.That(status).IsEqualTo(DeliveryStatus.Retrying);
        _ = await Assert.That(await _stream.Find(new(), timeout.Token)).HasSingleItem();

        async Task Policy(Event message, CancellationToken cancellationToken)
        {
            Task<Result<int>> child = _stream.Execute(_request, Nested, cancellationToken);
            _ = await _stream.Append([new TestData.AlternateFact()], TestData.Identity, message.Revision, cancellationToken);
            release.SetResult();

            try
            {
                _ = await child;
            }
            catch (StreamConcurrencyException error)
            {
                conflict = error;

                throw;
            }
        }

        async Task<Result<int>> Nested(CancellationToken cancellationToken)
        {
            await release.Task.WaitAsync(cancellationToken);

            return await Save(cancellationToken);
        }
    }

    [Test]
    public async Task GivenActiveDeliveryThenOnlyItsSubscriptionAndNestedRequestAreReserved()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(_timeout);
        var other = new Subscription("billing", _subscription.Fact);
        var staged = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = await _stream.Initiate([new TestData.TestFact()], TestData.Identity, timeout.Token);
        Task<DeliveryStatus> owner = _stream.Deliver(_subscription, Write, timeout.Token);
        await staged.Task.WaitAsync(timeout.Token);

        // Act
        DeliveryStatus duplicate = await _stream.Deliver(_subscription, Acknowledge, timeout.Token);
        DeliveryStatus independent = await _stream.Deliver(other, Acknowledge, timeout.Token);
        ImmutableArray<Event> before = await _stream.Find(new(), timeout.Token);
        Task<Result<int>> retry = _stream.Execute(_request, Succeed, timeout.Token);
        bool waiting = !retry.IsCompleted;
        release.SetResult();
        DeliveryStatus committed = await owner;
        Result<int> replay = await retry;

        // Assert
        _ = await Assert.That(duplicate).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(independent).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(before).HasSingleItem();
        _ = await Assert.That(waiting).IsTrue();
        _ = await Assert.That(committed).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(replay.Value).IsEqualTo(TestData.AlternateValue);
        _ = await Assert.That((await _stream.Find(new(), timeout.Token)).Length).IsEqualTo(2);
        _ = await Assert.That(await _stream.Deliver(_subscription, Acknowledge, timeout.Token)).IsEqualTo(DeliveryStatus.Idle);

        async Task Write(Event message, CancellationToken cancellationToken)
        {
            _ = await _stream.Execute(_request, Save, cancellationToken);
            staged.SetResult();
            await release.Task.WaitAsync(cancellationToken);
        }
    }

    [Test]
    public async Task GivenTwoPoliciesRequestingTheSameKeysInOppositeOrderThenRetriesWithoutDeadlocking()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(_timeout);
        var second = new Subscription("billing", _subscription.Fact, retryDelay: TimeSpan.Zero);
        var other = new IdempotencyRequest(TestData.AlternateIdentity, "update", "worker", "original");
        var staged = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = await _stream.Initiate([new TestData.TestFact()], TestData.Identity, timeout.Token);
        Task<DeliveryStatus> first = _stream.Deliver(_subscription, First, timeout.Token);
        await staged.Task.WaitAsync(timeout.Token);

        // Act
        DeliveryStatus conflict = await _stream.Deliver(second, Second, timeout.Token);
        release.SetResult();
        DeliveryStatus completed = await first;
        DeliveryStatus retried = await _stream.Deliver(second, Second, timeout.Token);

        // Assert
        _ = await Assert.That(conflict).IsEqualTo(DeliveryStatus.Retrying);
        _ = await Assert.That(completed).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(retried).IsEqualTo(DeliveryStatus.Delivered);

        async Task First(Event message, CancellationToken cancellationToken)
        {
            _ = await _stream.Execute(_request, Succeed, cancellationToken);
            staged.SetResult();
            await release.Task.WaitAsync(cancellationToken);
            _ = await _stream.Execute(other, Succeed, cancellationToken);
        }

        async Task Second(Event message, CancellationToken cancellationToken)
        {
            _ = await _stream.Execute(other, Succeed, cancellationToken);
            _ = await _stream.Execute(_request, Succeed, cancellationToken);
        }
    }

    [Test]
    public async Task GivenStaleRevisionThenRollsBackNestedReceiptsAndRetriesTheOriginalEvent()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(_timeout);
        var staged = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        DateTimeOffset initial = await _stream.Initiate([new TestData.TestFact()], TestData.Identity, timeout.Token);
        Task<DeliveryStatus> owner = _stream.Deliver(_subscription, Write, timeout.Token);
        await staged.Task.WaitAsync(timeout.Token);

        // Act
        var winner = new TestData.AlternateFact();
        _ = await _stream.Append([winner], TestData.Identity, new(initial, 1), timeout.Token);
        release.SetResult();
        DeliveryStatus stale = await owner;
        Result<int> fresh = await _stream.Execute(_request, Succeed, timeout.Token);
        DeliveryStatus retried = await _stream.Deliver(_subscription, Acknowledge, timeout.Token);
        ImmutableArray<Event> committed = await _stream.Find(new(), timeout.Token);

        // Assert
        _ = await Assert.That(stale).IsEqualTo(DeliveryStatus.Retrying);
        _ = await Assert.That(fresh.Value).IsEqualTo(TestData.DefaultValue);
        _ = await Assert.That(retried).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(committed.Length).IsEqualTo(2);
        _ = await Assert.That(committed[^1].Fact).IsSameReferenceAs(winner);

        async Task Write(Event message, CancellationToken cancellationToken)
        {
            _ = await _stream.Execute(_request, Save, cancellationToken);
            _ = await _stream.Append([new TestData.AlternateFact()], TestData.Identity, message.Revision, cancellationToken);
            staged.SetResult();
            await release.Task.WaitAsync(cancellationToken);
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenAnUncommittedMutationThenItsBatchesAreEligibleOnlyOnceAfterCommit(bool commit)
    {
        // Arrange
        using var timeout = new CancellationTokenSource(_timeout);
        var staged = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var aggregate = new Subscription(_subscription.Name, typeof(Fact<TestData.TestAggregate>));
        Task<Result<int>> pending = _stream.Execute<int>(_request, Write, timeout.Token);
        await staged.Task.WaitAsync(timeout.Token);

        // Act
        DeliveryStatus before = await _stream.Deliver(aggregate, Acknowledge, timeout.Token);
        release.SetResult();
        _ = await pending;
        _ = await _stream.Execute(_request, Succeed, timeout.Token);
        List<Event> after = await Drain(aggregate);
        List<Event> typed = await Drain(_subscription);

        // Assert
        _ = await Assert.That(before).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(after.Count).IsEqualTo(commit ? 4 : 0);
        _ = await Assert.That(typed.Count).IsEqualTo(commit ? 2 : 0);

        async Task<Result<int>> Write(CancellationToken cancellationToken)
        {
            DateTimeOffset initial = await _stream.Initiate([new TestData.TestFact(), new TestData.AlternateFact()], TestData.Identity, cancellationToken);
            _ = await _stream.Append([new TestData.AlternateFact(), new TestData.TestFact()], TestData.Identity, new(initial, 2), cancellationToken);
            staged.SetResult();
            await release.Task.WaitAsync(cancellationToken);

            return commit ? TestData.DefaultValue : TestData.CreateFailure();
        }
    }
}