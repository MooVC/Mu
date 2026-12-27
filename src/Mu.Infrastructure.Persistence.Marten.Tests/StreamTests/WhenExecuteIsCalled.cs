namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using global::Marten;
using Mu.Communications.Messaging;
using Mu.Modelling.Services;
using Mu.Modelling.State;
using Mu.Persistence;

[Category("Integration")]
[Explicit]
[ClassDataSource<PostgreSqlDatabase>(Shared = SharedType.PerAssembly)]
public sealed partial class WhenExecuteIsCalled(PostgreSqlDatabase database)
{
    private const int Amount = 25;
    private const string Fingerprint = "original";
    private const string Operation = "credit";
    private const string Scope = "customer";

    [Test]
    public async Task GivenMultipleSavesWhenReopenedThenReplaysTheOriginalResultAndCommitsOnlyOnce()
    {
        // Arrange
        const int revisions = 2;
        string schema = PostgreSqlDatabase.NewSchema();
        Guid identity = Guid.NewGuid();
        var request = new IdempotencyRequest(Guid.NewGuid(), Operation, Scope, Fingerprint);
        Result<int> initial;

        await using (IDocumentStore documents = database.OpenStore(schema))
        {
            var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);

            initial = await subject.Execute<int>(
                request,
                async token =>
                {
                    DateTimeOffset opened = await subject.Initiate([new Account.Credited(Amount)], identity, token);
                    _ = await subject.Append([new Account.Credited(Amount)], identity, new Revision(opened, 1), token);
                    ImmutableArray<Event> current = await subject.Find(new(Identity: identity), token);

                    return current.Length;
                },
                CancellationToken.None);
        }

        // Act
        await using IDocumentStore restarted = database.OpenStore(schema);
        var reader = new Stream<Account, Guid>(restarted, Account.Category, Account.FactTypes);
        Result<int> replay = await reader.Execute<int>(request, _ => throw new InvalidOperationException(), CancellationToken.None);
        ImmutableArray<Event> events = await reader.Find(new(Identity: identity), CancellationToken.None);

        // Assert
        _ = await Assert.That(initial.Value).IsEqualTo(revisions);
        _ = await Assert.That(replay.Value).IsEqualTo(initial.Value);
        _ = await Assert.That(events.Length).IsEqualTo(revisions);
    }

    [Test]
    public async Task GivenFailedValidationAfterSaveThenReplaysOnlyTheFailure()
    {
        // Arrange
        const string message = "Balance exceeds the limit.";
        var request = new IdempotencyRequest(Guid.NewGuid(), Operation, Scope, Fingerprint);
        Guid identity = Guid.NewGuid();
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
        var store = new WriteStore<Account, Guid>(subject, new ReflectionTransform<Account>(Substitute.For<IServiceProvider>()));
        Account account = new Account().Propose(new Account.Credited(Amount), new Account.Credit());

        // Act
        Result<Guid> initial = await subject.Execute<Guid>(
            request,
            async token =>
            {
                _ = await store.Save(account, identity, token);

                return new ValidationResult(message, [nameof(Account.Balance)]);
            },
            CancellationToken.None);

        Result<Guid> replay = await subject.Execute<Guid>(request, _ => throw new InvalidOperationException(), CancellationToken.None);
        ImmutableArray<Event> history = await subject.Find(new(Identity: identity), CancellationToken.None);

        // Assert
        _ = await Assert.That(initial.IsSuccessful).IsFalse();
        _ = await Assert.That(replay.IsSuccessful).IsFalse();
        ValidationResult failure = await Assert.That(replay.Failures).HasSingleItem();
        _ = await Assert.That(failure.ErrorMessage).IsEqualTo(message);
        _ = await Assert.That(failure.MemberNames.Single()).IsEqualTo(nameof(Account.Balance));
        _ = await Assert.That(history).IsEmpty();
    }

    [Test]
    [Arguments(false, typeof(InvalidOperationException))]
    [Arguments(true, typeof(OperationCanceledException))]
    public async Task GivenAnInterruptionAfterSaveThenRollsBackFactsAndAllowsRetry(bool cancel, Type expected)
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var request = new IdempotencyRequest(Guid.NewGuid(), Operation, Scope, Fingerprint);
        Guid identity = Guid.NewGuid();
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
        var store = new WriteStore<Account, Guid>(subject, new ReflectionTransform<Account>(Substitute.For<IServiceProvider>()));
        Account account = new Account().Propose(new Account.Credited(Amount), new Account.Credit());

        // Act
        Exception? error = await Assert.ThrowsAsync(() => subject.Execute<Guid>(
            request,
            async token =>
            {
                _ = await store.Save(account, identity, token);

                if (!cancel)
                {
                    throw new InvalidOperationException();
                }

                await source.CancelAsync();

                return identity;
            },
            source.Token));

        ImmutableArray<Event> beforeRetry = await subject.Find(new(Identity: identity), CancellationToken.None);

        Result<Guid> retried = await subject.Execute<Guid>(
            request,
            async token =>
            {
                _ = await store.Save(account, identity, token);

                return identity;
            },
            CancellationToken.None);

        ImmutableArray<Event> afterRetry = await subject.Find(new(Identity: identity), CancellationToken.None);

        // Assert
        _ = await Assert.That(error?.GetType()).IsEqualTo(expected);
        _ = await Assert.That(beforeRetry).IsEmpty();
        _ = await Assert.That(retried.Value).IsEqualTo(identity);
        _ = await Assert.That(afterRetry).HasSingleItem();
    }

    [Test]
    public async Task GivenADifferentFingerprintThenRejectsTheChangeBeforeInvokingTheCallback()
    {
        // Arrange
        Guid identity = Guid.NewGuid();
        var original = new IdempotencyRequest(identity, Operation, Scope, Fingerprint);
        var modified = new IdempotencyRequest(identity, Operation, Scope, "modified");
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
        _ = await subject.Execute(original, _ => Task.FromResult<Result<int>>(Amount), CancellationToken.None);

        // Act
        IdempotencyConflictException? error = await Assert.ThrowsAsync<IdempotencyConflictException>(() =>
            subject.Execute<int>(modified, _ => throw new InvalidOperationException(), CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.Identity).IsEqualTo(identity);
    }

    [Test]
    public async Task GivenAnExpiredReceiptThenAcceptsAndReplaysANewPayload()
    {
        // Arrange
        const int replacement = Amount * 2;
        Guid identity = Guid.NewGuid();
        var original = new IdempotencyRequest(identity, Operation, Scope, Fingerprint, TimeSpan.FromTicks(1));
        var modified = new IdempotencyRequest(identity, Operation, Scope, "modified", TimeSpan.MaxValue);
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
        _ = await subject.Execute(original, _ => Task.FromResult<Result<int>>(Amount), CancellationToken.None);

        // Act
        Result<int> next = await subject.Execute(modified, _ => Task.FromResult<Result<int>>(replacement), CancellationToken.None);
        Result<int> replay = await subject.Execute<int>(modified, _ => throw new InvalidOperationException(), CancellationToken.None);

        // Assert
        _ = await Assert.That(next.Value).IsEqualTo(replacement);
        _ = await Assert.That(replay.Value).IsEqualTo(replacement);
    }
}