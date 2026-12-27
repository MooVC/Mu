namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using System.Collections.Immutable;
using global::Marten;
using JasperFx;
using Mu.Communications.Messaging;
using Mu.Persistence;
using Npgsql;
using StreamIdentity = JasperFx.Events.StreamIdentity;

public sealed partial class WhenExecuteIsCalled
{
    [Test]
    public async Task GivenAReceiptWriteFailureWithExplicitSchemasThenRollsBackFactsAndAllowsRetry()
    {
        // Arrange
        const string constraint = "reject_receipt";
        string documents = PostgreSqlDatabase.NewSchema();
        string events = PostgreSqlDatabase.NewSchema();
        Guid identity = Guid.NewGuid();
        var request = new IdempotencyRequest(Guid.NewGuid(), Operation, Scope, Fingerprint);
        var settings = new NpgsqlConnectionStringBuilder(database.ConnectionString) { MaxPoolSize = 1 };

        await using (IDocumentStore setup = Open(AutoCreate.CreateOrUpdate))
        {
            await setup.Storage.ApplyAllConfiguredChangesToDatabaseAsync();
        }

        await using IDocumentStore store = Open(AutoCreate.None);
        var subject = new Stream<Account, Guid>(store, Account.Category, Account.FactTypes);
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();

        // Fail the receipt insertion after the event was successfully written into the transaction.
        string table = $"{documents}.mt_doc_mu_idempotency";
        await using var reject = new NpgsqlCommand($"ALTER TABLE {table} ADD CONSTRAINT {constraint} CHECK (false)", connection);
        _ = await reject.ExecuteNonQueryAsync();

        // Act
        Exception? error = await Assert.ThrowsAsync(() => subject.Execute(request, Credit, CancellationToken.None));
        ImmutableArray<Event> rolledBack = await subject.Find(new(Identity: identity), CancellationToken.None);
        await using var allow = new NpgsqlCommand($"ALTER TABLE {table} DROP CONSTRAINT {constraint}", connection);
        _ = await allow.ExecuteNonQueryAsync();
        Result<Guid> retried = await subject.Execute(request, Credit, CancellationToken.None);
        ImmutableArray<Event> history = await subject.Find(new(Identity: identity), CancellationToken.None);

        // Assert
        _ = await Assert.That(((PostgresException)error!.GetBaseException()).ConstraintName).IsEqualTo(constraint);
        _ = await Assert.That(rolledBack).IsEmpty();
        _ = await Assert.That(retried.Value).IsEqualTo(identity);
        _ = await Assert.That(history).HasSingleItem();

        async Task<Result<Guid>> Credit(CancellationToken token)
        {
            _ = await subject.Initiate([new Account.Credited(Amount)], identity, token);

            return identity;
        }

        IDocumentStore Open(AutoCreate mode)
        {
            return DocumentStore.For(options =>
            {
                options.Connection(settings.ConnectionString);
                options.DatabaseSchemaName = documents;
                options.Events.DatabaseSchemaName = events;
                options.Events.StreamIdentity = StreamIdentity.AsString;
                _ = options.Events.AddEventType<Fact>();
                _ = options.Schema.For<IdempotencyReceipt>();
                options.AutoCreateSchemaObjects = mode;
            });
        }
    }

    [Test]
    public async Task GivenANullResultAfterSavingThenRollsBackAndIdentifiesTheResult()
    {
        // Arrange
        Guid identity = Guid.NewGuid();
        var request = new IdempotencyRequest(Guid.NewGuid(), Operation, Scope, Fingerprint);
        await using IDocumentStore documents = database.OpenStore();
        var subject = new Stream<Account, Guid>(documents, Account.Category, Account.FactTypes);

        // Act
        ArgumentNullException? error = await Assert.ThrowsAsync<ArgumentNullException>(() => subject.Execute<Guid>(
            request,
            async token =>
            {
                _ = await subject.Initiate([new Account.Credited(Amount)], identity, token);

                return default!;
            },
            CancellationToken.None));

        // Assert
        _ = await Assert.That(error?.ParamName).IsEqualTo("result");
        _ = await Assert.That(error!.Message).StartsWith(Stream_Resources.InvokeResultRequired);
        _ = await Assert.That(await subject.Find(new(Identity: identity), CancellationToken.None)).IsEmpty();
    }
}