namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using System.Collections.Immutable;
using global::Marten;
using Mu.Communications.Messaging;
using Mu.Modelling.State;
using Mu.Persistence;
using Npgsql;

[Category("Integration")]
[Explicit]
[ClassDataSource<PostgreSqlDatabase>(Shared = SharedType.PerAssembly)]
public sealed class WhenAppendIsCalled(PostgreSqlDatabase database)
{
    private const ulong FirstRevision = 1;

    [Test]
    public async Task GivenMissingStreamThenDoesNotCreateItImplicitly()
    {
        // Arrange
        Guid identity = Guid.NewGuid();
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
        var fact = new Account.Credited(10);
        var expected = new Revision(DateTimeOffset.UnixEpoch, FirstRevision);

        // Act
        ArgumentOutOfRangeException? error = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            subject.Append([fact], identity, default, CancellationToken.None));

        _ = await Assert.ThrowsAsync<StreamConcurrencyException>(() => subject.Append([fact], identity, expected, CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo("revision");
        _ = await Assert.That(await subject.Find(new(Identity: identity), CancellationToken.None)).IsEmpty();
    }

    [Test]
    public async Task GivenCompetingWritersAtTheSameRevisionThenOnlyOneCommits()
    {
        // Arrange
        const ulong secondRevision = 2;
        Guid identity = Guid.NewGuid();
        string schema = PostgreSqlDatabase.NewSchema();
        await using IDocumentStore first = database.OpenStore(schema);
        await using IDocumentStore second = database.OpenStore(schema);
        var left = new Stream<Account, Guid>(first, Account.Category, Account.FactTypes);
        var right = new Stream<Account, Guid>(second, Account.Category, Account.FactTypes);
        DateTimeOffset initial = await left.Initiate([new Account.Credited(10)], identity, CancellationToken.None);
        var expected = new Revision(initial, FirstRevision);

        // Act
        Account.Credited?[] results = await Task.WhenAll(
            TryAppend(left, identity, expected, new Account.Credited(20)),
            TryAppend(right, identity, expected, new Account.Credited(30)));

        ImmutableArray<Event> history = await left.Find(new(Identity: identity), CancellationToken.None);

        // Assert
        Account.Credited winner = await Assert.That(results.OfType<Account.Credited>()).HasSingleItem();
        _ = await Assert.That(history.Length).IsEqualTo(2);
        _ = await Assert.That(history[^1].Fact).IsEqualTo(winner);
        _ = await Assert.That(((Event<Account.Credited, Guid>)history[^1]).Origin.Revision).IsEqualTo(secondRevision);
    }

    [Test]
    public async Task GivenPostgreSqlRejectsTheSecondFactThenRollsBackTheEntireBatch()
    {
        // Arrange
        const string constraint = "reject_third_revision";
        Guid identity = Guid.NewGuid();
        string schema = PostgreSqlDatabase.NewSchema();
        await using IDocumentStore documents = database.OpenStore(schema);
        var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);
        var original = new Account.Credited(10);
        DateTimeOffset initial = await subject.Initiate([original], identity, CancellationToken.None);
        var expected = new Revision(initial, FirstRevision);

        // Fail inside PostgreSQL after the first event in the batch has passed validation.
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var reject = new NpgsqlCommand($"ALTER TABLE {schema}.mt_events ADD CONSTRAINT {constraint} CHECK (version <> 3)", connection);
        _ = await reject.ExecuteNonQueryAsync();

        // Act
        Exception? failure = await Assert.ThrowsAsync(() => subject.Append(
            [new Account.Credited(20), new Account.Credited(30)],
            identity,
            expected,
            CancellationToken.None));

        ImmutableArray<Event> history = await subject.Find(new(Identity: identity), CancellationToken.None);
        _ = await subject.Append([new Account.Credited(20)], identity, expected, CancellationToken.None);
        ImmutableArray<Event> retried = await subject.Find(new(Identity: identity), CancellationToken.None);

        // Assert
        var error = (PostgresException)failure!.GetBaseException();
        _ = await Assert.That(error.ConstraintName).IsEqualTo(constraint);
        Event remaining = await Assert.That(history).HasSingleItem();
        _ = await Assert.That(remaining.Fact).IsEqualTo(original);
        _ = await Assert.That(((Event<Account.Credited, Guid>)retried[^1]).Origin.Revision).IsEqualTo(FirstRevision + 1);
    }

    private static async Task<Account.Credited?> TryAppend(IStream<Guid> stream, Guid identity, Revision revision, Account.Credited fact)
    {
        try
        {
            _ = await stream.Append([fact], identity, revision, CancellationToken.None);

            return fact;
        }
        catch (StreamConcurrencyException)
        {
            return default;
        }
    }
}