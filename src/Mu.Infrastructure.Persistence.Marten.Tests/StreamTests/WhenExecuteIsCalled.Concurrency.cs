namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using System.Collections.Immutable;
using global::Marten;
using Mu.Communications.Messaging;
using Mu.Modelling.State;
using Mu.Persistence;

public sealed partial class WhenExecuteIsCalled
{
    [Test]
    public async Task GivenConcurrentHostsThenCoordinatesOnlyTheMatchingKeyAndHidesProvisionalFacts()
    {
        // Arrange
        var request = new IdempotencyRequest(Guid.NewGuid(), Operation, Scope, Fingerprint);
        Guid identity = Guid.NewGuid();
        Guid unrelated = Guid.NewGuid();
        string schema = PostgreSqlDatabase.NewSchema();
        await using IDocumentStore first = database.OpenStore(schema);
        await using IDocumentStore second = database.OpenStore(schema);
        var writer = new Stream<Account, Guid>(first, Account.Category, Account.FactTypes);
        var reader = new Stream<Account, Guid>(second, Account.Category, Account.FactTypes);
        var separate = new Stream<Account, Guid>(second, "archived", Account.FactTypes);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        // Act
        Task<Result<Guid>> original = writer.Execute<Guid>(
            request,
            async token =>
            {
                _ = await writer.Initiate([new Account.Credited(Amount)], identity, token);
                entered.SetResult();
                await release.Task.WaitAsync(token);

                return identity;
            },
            timeout.Token);

        await entered.Task.WaitAsync(timeout.Token);
        Task<Result<Guid>> duplicate = reader.Execute<Guid>(request, _ => throw new InvalidOperationException(), timeout.Token);
        ImmutableArray<Event> uncommitted;
        Result<Guid> independent;
        OperationCanceledException? error;

        try
        {
            independent = await separate.Execute(request, _ => Task.FromResult<Result<Guid>>(unrelated), timeout.Token);
            uncommitted = await reader.Find(new(Identity: identity), timeout.Token);

            // A second waiter can cancel without interrupting the owner or the first waiter.
            using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(150));

            error = await Assert.ThrowsAsync<OperationCanceledException>(() =>
                reader.Execute<Guid>(request, _ => throw new InvalidOperationException(), cancel.Token));
        }
        finally
        {
            release.SetResult();
        }

        Result<Guid>[] outcomes = await Task.WhenAll(original, duplicate);
        ImmutableArray<Event> committed = await reader.Find(new(Identity: identity), timeout.Token);

        // Assert
        _ = await Assert.That(independent.Value).IsEqualTo(unrelated);
        _ = await Assert.That(error).IsNotNull();
        _ = await Assert.That(uncommitted).IsEmpty();
        _ = await Assert.That(outcomes[0].Value).IsEqualTo(identity);
        _ = await Assert.That(outcomes[1].Value).IsEqualTo(identity);
        _ = await Assert.That(committed).HasSingleItem();
    }

    [Test]
    public async Task GivenDifferentRequestsTargetingTheSameRevisionThenOnlyTheWinnerHasAReceipt()
    {
        // Arrange
        Guid identity = Guid.NewGuid();
        var winner = new IdempotencyRequest(Guid.NewGuid(), Operation, Scope, Fingerprint);
        var stale = new IdempotencyRequest(Guid.NewGuid(), Operation, Scope, Fingerprint);
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
        DateTimeOffset opened = await subject.Initiate([new Account.Credited(Amount)], identity, CancellationToken.None);
        var expected = new Revision(opened, 1);

        // Act
        Result<Revision> committed = await subject.Execute(winner, Credit, CancellationToken.None);
        _ = await Assert.ThrowsAsync<StreamConcurrencyException>(() => subject.Execute(stale, Credit, CancellationToken.None));
        _ = await Assert.ThrowsAsync<StreamConcurrencyException>(() => subject.Execute(stale, Credit, CancellationToken.None));
        Result<Revision> replay = await subject.Execute(winner, Credit, CancellationToken.None);
        ImmutableArray<Event> history = await subject.Find(new(Identity: identity), CancellationToken.None);

        // Assert
        _ = await Assert.That(history.Length).IsEqualTo(2);
        _ = await Assert.That(replay.Value).IsEqualTo(committed.Value);

        async Task<Result<Revision>> Credit(CancellationToken token)
        {
            DateTimeOffset timestamp = await subject.Append([new Account.Credited(Amount)], identity, expected, token);

            return new Revision(timestamp, expected.Number + 1);
        }
    }

    [Test]
    public async Task GivenNestedExecutionOnTheSameStreamThenRejectsTheInnerOperationAndAllowsRetry()
    {
        // Arrange
        var outer = new IdempotencyRequest(Guid.NewGuid(), Operation, Scope, Fingerprint);
        var inner = new IdempotencyRequest(Guid.NewGuid(), Operation, Scope, Fingerprint);
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);

        // Act
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => subject.Execute(
            outer,
            token => subject.Execute(inner, _ => Task.FromResult<Result<int>>(Amount), token),
            CancellationToken.None));

        Result<int> retry = await subject.Execute(outer, _ => Task.FromResult<Result<int>>(Amount), CancellationToken.None);

        // Assert
        _ = await Assert.That(retry.Value).IsEqualTo(Amount);
    }
}