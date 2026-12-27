namespace Mu.Persistence.InMemoryStreamTests;

using Mu.Modelling.Services;
using Mu.Modelling.State;
using Mu.Testing;

public sealed partial class WhenExecuteIsCalled
{
    private const string Fingerprint = "original";
    private const string Operation = "create";
    private const string Scope = "caller";

    private readonly IdempotencyRequest _request = new(TestData.Correlation, Operation, Scope, Fingerprint);
    private readonly InMemoryStream<Guid> _subject = new();

    [Test]
    [Arguments("request")]
    [Arguments("execute")]
    public async Task GivenNullArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        IdempotencyRequest request = missing == nameof(request) ? default! : _request;
        Func<CancellationToken, Task<Result<int>>> execute = missing == nameof(execute) ? default! : Succeed;

        string expected = missing == nameof(request)
            ? InMemoryStream_Resources.ExecuteRequestRequired
            : InMemoryStream_Resources.ExecuteCallbackRequired;

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _subject.Execute(request, execute, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo(missing);
        _ = await Assert.That(error!.Message).StartsWith(expected);
    }

    [Test]
    public async Task GivenCanceledTokenThenDoesNotInvokeTheCallback()
    {
        // Arrange
        var token = new CancellationToken(canceled: true);
        Func<CancellationToken, Task<Result<int>>> execute = Substitute.For<Func<CancellationToken, Task<Result<int>>>>();

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _subject.Execute(_request, execute, token));

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(token);
        _ = await Assert.That(execute.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task GivenCompletedRequestWhenTheReturnedValueIsModifiedThenReplaysTheOriginalSnapshot()
    {
        // Arrange
        int[] values = [TestData.DefaultValue];
        Result<int[]> original = await _subject.Execute(_request, _ => Task.FromResult<Result<int[]>>(values), CancellationToken.None);
        original.Value![0] = TestData.AlternateValue;

        // Act
        Result<int[]> replay = await _subject.Execute<int[]>(_request, _ => throw new InvalidOperationException(), CancellationToken.None);

        // Assert
        _ = await Assert.That(replay.Value![0]).IsEqualTo(TestData.DefaultValue);
    }

    [Test]
    public async Task GivenDifferentPayloadThenRejectsTheRequestAndPreservesTheOriginalResult()
    {
        // Arrange
        var changed = new IdempotencyRequest(_request.Identity, Operation, Scope, "changed");
        _ = await _subject.Execute(_request, Succeed, CancellationToken.None);

        // Act
        IdempotencyConflictException? error = await Assert.ThrowsAsync<IdempotencyConflictException>(() =>
            _subject.Execute(changed, Succeed, CancellationToken.None));

        Result<int> replay = await _subject.Execute<int>(_request, _ => throw new InvalidOperationException(), CancellationToken.None);

        // Assert
        _ = await Assert.That(error?.Identity).IsEqualTo(_request.Identity);
        _ = await Assert.That(replay.Value).IsEqualTo(TestData.DefaultValue);
    }

    [Test]
    public async Task GivenValidationFailureThenReplaysTheFailureWithoutCommittingFacts()
    {
        // Arrange
        _ = await _subject.Execute<int>(_request, Reject, CancellationToken.None);

        // Act
        Result<int> result = await _subject.Execute(_request, Succeed, CancellationToken.None);

        // Assert
        _ = await Assert.That(result.IsSuccessful).IsFalse();
        _ = await Assert.That(result.Failures.Single().ErrorMessage).IsEqualTo(TestData.FailureMessage);
        _ = await Assert.That(await _subject.Find(new(), CancellationToken.None)).IsEmpty();

        async Task<Result<int>> Reject(CancellationToken cancellationToken)
        {
            _ = await _subject.Initiate([new TestData.TestFact()], TestData.Identity, cancellationToken);

            return TestData.CreateFailure();
        }
    }

    [Test]
    public async Task GivenExceptionAfterSaveThenRollsBackTheWriteAndAllowsRetry()
    {
        // Arrange
        var transform = new Transform<TestData.TestAggregate, TestData.TestFact>([new TestData.TestTransform()]);
        var store = new WriteStore<TestData.TestAggregate, Guid>(_subject, transform);
        TestData.TestAggregate aggregate = TestData.CreateAggregateWithChanges(default, new TestData.TestFact());

        // Act
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => _subject.Execute<Revision>(_request, Fail, CancellationToken.None));
        TestData.TestAggregate? discarded = await store.Get(TestData.Identity, ulong.MaxValue, CancellationToken.None);
        Result<Revision> retried = await _subject.Execute<Revision>(_request, Save, CancellationToken.None);
        Result<Revision> replay = await _subject.Execute<Revision>(_request, Fail, CancellationToken.None);

        // Assert
        _ = await Assert.That(discarded).IsNull();
        _ = await Assert.That(retried.Value.Number).IsEqualTo(1UL);
        _ = await Assert.That(replay.Value).IsEqualTo(retried.Value);
        _ = await Assert.That(await _subject.Find(new(), CancellationToken.None)).HasSingleItem();

        async Task<Result<Revision>> Fail(CancellationToken cancellationToken)
        {
            _ = await Save(cancellationToken);

            throw new InvalidOperationException();
        }

        async Task<Result<Revision>> Save(CancellationToken cancellationToken)
        {
            return await store.Save(aggregate, TestData.Identity, cancellationToken);
        }
    }

    [Test]
    public async Task GivenCancellationAfterWritingThenDiscardsTheCommitEvenIfTheCallbackReturnsSuccess()
    {
        // Arrange
        using var source = new CancellationTokenSource();

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _subject.Execute<int>(_request, Cancel, source.Token));

        Result<int> retry = await _subject.Execute(_request, Succeed, CancellationToken.None);

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(source.Token);
        _ = await Assert.That(retry.Value).IsEqualTo(TestData.DefaultValue);
        _ = await Assert.That(await _subject.Find(new(), CancellationToken.None)).IsEmpty();

        async Task<Result<int>> Cancel(CancellationToken cancellationToken)
        {
            _ = await _subject.Initiate([new TestData.TestFact()], TestData.Identity, cancellationToken);
            await source.CancelAsync();

            return TestData.AlternateValue;
        }
    }

    [Test]
    public async Task GivenUnserializableResultThenDiscardsTheWritesAndAllowsRetry()
    {
        // Arrange
        var fact = new TestData.TestFact();

        // Act
        _ = await Assert.ThrowsAsync<NotSupportedException>(() => _subject.Execute<Type>(_request, Unsupported, CancellationToken.None));
        Result<int> retry = await _subject.Execute(_request, Succeed, CancellationToken.None);

        // Assert
        _ = await Assert.That(retry.Value).IsEqualTo(TestData.DefaultValue);
        _ = await Assert.That(await _subject.Find(new(), CancellationToken.None)).IsEmpty();

        async Task<Result<Type>> Unsupported(CancellationToken cancellationToken)
        {
            _ = await _subject.Initiate([fact], TestData.Identity, cancellationToken);

            return fact.GetType();
        }
    }

    [Test]
    public async Task GivenLimitedRetentionThenExpiresFromCompletionWithoutExtendingOnReplay()
    {
        // Arrange
        TimeSpan retention = TimeSpan.FromMinutes(1);
        var request = new IdempotencyRequest(_request.Identity, Operation, Scope, Fingerprint, retention);
        using var semaphore = new SemaphoreSlim(1, 1);
        TimeProvider clock = Substitute.For<TimeProvider>();
        DateTimeOffset now = TestData.CommittedAt;
        _ = clock.GetUtcNow().Returns(_ => now);
        var subject = new InMemoryStream<Guid>(semaphore, clock);
        _ = await subject.Execute(request, Complete, CancellationToken.None);

        // Act
        now += retention / 2;
        Result<int> replay = await subject.Execute(request, Succeed, CancellationToken.None);
        now += retention / 2;
        Result<int> fresh = await subject.Execute(request, Succeed, CancellationToken.None);

        // Assert
        _ = await Assert.That(replay.Value).IsEqualTo(TestData.AlternateValue);
        _ = await Assert.That(fresh.Value).IsEqualTo(TestData.DefaultValue);

        Task<Result<int>> Complete(CancellationToken cancellationToken)
        {
            now += retention;

            return Task.FromResult<Result<int>>(TestData.AlternateValue);
        }
    }

    private static Task<Result<int>> Succeed(CancellationToken cancellationToken)
    {
        return Task.FromResult<Result<int>>(TestData.DefaultValue);
    }
}