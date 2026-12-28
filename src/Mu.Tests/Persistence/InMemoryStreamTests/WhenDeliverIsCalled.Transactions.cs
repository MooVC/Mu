namespace Mu.Persistence.InMemoryStreamTests;

using System.Collections.Immutable;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;
using Mu.Modelling.State;
using Mu.Testing;

public sealed partial class WhenDeliverIsCalled
{
    private readonly IdempotencyRequest _request = new(TestData.Correlation, "change", "worker", "original");

    [Test]
    public async Task GivenAWriteInsideAFailedPolicyThenRollsBackItsChangesAndRetriesTheOriginalEvent()
    {
        // Arrange
        _ = await _stream.Initiate([new TestData.TestFact()], TestData.Identity, CancellationToken.None);
        var attempts = new List<Guid>();

        // Act
        DeliveryStatus failed = await _stream.Deliver(_subscription, Write, CancellationToken.None);
        ImmutableArray<Event> initial = await _stream.Find(new(), CancellationToken.None);
        DeliveryStatus retried = await _stream.Deliver(_subscription, Write, CancellationToken.None);
        DeliveryStatus drained = await _stream.Deliver(_subscription, Write, CancellationToken.None);
        ImmutableArray<Event> committed = await _stream.Find(new(), CancellationToken.None);

        // Assert
        _ = await Assert.That(failed).IsEqualTo(DeliveryStatus.Retrying);
        _ = await Assert.That(initial).HasSingleItem();
        _ = await Assert.That(retried).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(drained).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(attempts.SequenceEqual([initial[0].Fact.Identity, initial[0].Fact.Identity])).IsTrue();
        _ = await Assert.That(committed.Length).IsEqualTo(2);
        _ = await Assert.That(committed[1].Fact).IsTypeOf<TestData.AlternateFact>();

        async Task Write(Event message, CancellationToken cancellationToken)
        {
            attempts.Add(message.Fact.Identity);
            _ = await _stream.Initiate([new TestData.AlternateFact()], TestData.AlternateIdentity, cancellationToken);

            if (attempts.Count == 1)
            {
                throw new InvalidOperationException();
            }
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenCancellationAfterWritingThenDiscardsNestedWritesWithoutConsumingAnAttempt(bool throwCancellation)
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var subscription = new Subscription(_subscription.Name, _subscription.Fact, maxAttempts: 1);
        _ = await _stream.Initiate([new TestData.TestFact()], TestData.Identity, CancellationToken.None);

        // Act
        OperationCanceledException? error = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _stream.Deliver(subscription, Cancel, source.Token));

        Result<int> fresh = await _stream.Execute(_request, Succeed, CancellationToken.None);
        DeliveryStatus attempted = await _stream.Deliver(subscription, Acknowledge, CancellationToken.None);

        // Assert
        _ = await Assert.That(error?.CancellationToken).IsEqualTo(source.Token);
        _ = await Assert.That(fresh.Value).IsEqualTo(TestData.DefaultValue);
        _ = await Assert.That(attempted).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(await _stream.GetDeadLetters(subscription, CancellationToken.None)).IsEmpty();
        _ = await Assert.That(await _stream.Find(new(), CancellationToken.None)).HasSingleItem();

        async Task Cancel(Event message, CancellationToken cancellationToken)
        {
            _ = await _stream.Execute(_request, Save, cancellationToken);
            await source.CancelAsync();

            if (throwCancellation)
            {
                throw new OperationCanceledException(cancellationToken);
            }
        }
    }

    [Test]
    public async Task GivenNestedRequestsThenCommitsThePolicyWritesAndIdempotencyReceiptTogether()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(_timeout);
        _ = await _stream.Initiate([new TestData.TestFact()], TestData.Identity, timeout.Token);
        int executions = 0;
        int replayed = 0;
        int visible = 0;

        // Act
        DeliveryStatus failed = await _stream.Deliver(_subscription, Policy, timeout.Token);
        ImmutableArray<Event> discarded = await _stream.Find(new(), timeout.Token);
        DeliveryStatus succeeded = await _stream.Deliver(_subscription, Policy, timeout.Token);
        Result<int> replay = await _stream.Execute(_request, Succeed, timeout.Token);
        ImmutableArray<Event> committed = await _stream.Find(new(), timeout.Token);

        // Assert
        _ = await Assert.That(failed).IsEqualTo(DeliveryStatus.Retrying);
        _ = await Assert.That(discarded).HasSingleItem();
        _ = await Assert.That(succeeded).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(replayed).IsEqualTo(TestData.AlternateValue);
        _ = await Assert.That(replay.Value).IsEqualTo(TestData.AlternateValue);
        _ = await Assert.That(visible).IsEqualTo(3);
        _ = await Assert.That(committed.Length).IsEqualTo(3);
        _ = await Assert.That(committed[^1].Revision.Number).IsEqualTo(3UL);
        _ = await Assert.That(executions).IsEqualTo(2);

        async Task Policy(Event message, CancellationToken cancellationToken)
        {
            _ = await _stream.Append([new TestData.AlternateFact()], TestData.Identity, message.Revision, cancellationToken);
            _ = await _stream.Execute<int>(_request, Append, cancellationToken);
            replayed = (await _stream.Execute(_request, Succeed, cancellationToken)).Value;
            visible = (await _stream.Find(new(), cancellationToken)).Length;

            if (executions == 1)
            {
                throw new InvalidOperationException();
            }
        }

        async Task<Result<int>> Append(CancellationToken cancellationToken)
        {
            executions++;
            Revision current = (await _stream.Find(new(), cancellationToken))[^1].Revision;
            _ = await _stream.Append([new TestData.AlternateFact()], TestData.Identity, current, cancellationToken);

            return TestData.AlternateValue;
        }
    }

    [Test]
    public async Task GivenRejectedNestedRequestThenCommitsTheValidationFailureAndOnlyTheOuterWrites()
    {
        // Arrange
        _ = await _stream.Initiate([new TestData.TestFact()], TestData.Identity, CancellationToken.None);

        // Act
        DeliveryStatus delivered = await _stream.Deliver(_subscription, Policy, CancellationToken.None);
        Result<int> replay = await _stream.Execute(_request, Succeed, CancellationToken.None);
        ImmutableArray<Event> committed = await _stream.Find(new(), CancellationToken.None);

        // Assert
        _ = await Assert.That(delivered).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(replay.IsSuccessful).IsFalse();
        _ = await Assert.That(replay.Failures.Single().ErrorMessage).IsEqualTo(TestData.FailureMessage);
        _ = await Assert.That(committed.Length).IsEqualTo(2);
        _ = await Assert.That(committed[^1].Revision.Number).IsEqualTo(2UL);

        async Task Policy(Event message, CancellationToken cancellationToken)
        {
            _ = await _stream.Append([new TestData.AlternateFact()], TestData.Identity, message.Revision, cancellationToken);
            _ = await _stream.Execute<int>(_request, Reject, cancellationToken);
        }

        async Task<Result<int>> Reject(CancellationToken cancellationToken)
        {
            _ = await Save(cancellationToken);

            return TestData.CreateFailure();
        }
    }

    [Test]
    public async Task GivenDeliveryInsideAnOrdinaryMutationThenRejectsTheNestedTransaction()
    {
        // Arrange
        _ = await _stream.Initiate([new TestData.TestFact()], TestData.Identity, CancellationToken.None);

        // Act
        InvalidOperationException? error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _stream.Execute<int>(_request, Nested, CancellationToken.None));

        // Assert
        _ = await Assert.That(error!.Message).IsEqualTo(InMemoryStream_Resources.DeliverNestedTransactionInvalid);
        _ = await Assert.That(await _stream.Deliver(_subscription, Acknowledge, CancellationToken.None)).IsEqualTo(DeliveryStatus.Delivered);

        async Task<Result<int>> Nested(CancellationToken cancellationToken)
        {
            _ = await _stream.Deliver(_subscription, Acknowledge, cancellationToken);

            return TestData.DefaultValue;
        }
    }

    private static Task<Result<int>> Succeed(CancellationToken cancellationToken)
    {
        return Task.FromResult<Result<int>>(TestData.DefaultValue);
    }

    private async Task<Result<int>> Save(CancellationToken cancellationToken)
    {
        _ = await _stream.Initiate([new TestData.AlternateFact()], TestData.AlternateIdentity, cancellationToken);

        return TestData.AlternateValue;
    }
}