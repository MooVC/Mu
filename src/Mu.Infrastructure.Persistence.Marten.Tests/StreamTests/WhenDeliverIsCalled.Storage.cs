namespace Mu.Infrastructure.Persistence.Marten.StreamTests;

using global::Marten;
using JasperFx;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;
using Npgsql;
using Weasel.Core;
using StreamIdentity = JasperFx.Events.StreamIdentity;

public sealed partial class WhenDeliverIsCalled
{
    [Test]
    [Arguments(Casing.CamelCase)]
    [Arguments(Casing.SnakeCase)]
    public async Task GivenExplicitMigrationsAndCustomSchemasThenReadsAliasesAndPendingRetries(Casing casing)
    {
        // Arrange
        const int limit = 2;
        var subscription = new Subscription(Consumer, typeof(Account.Credited), limit, TimeSpan.Zero);
        string documents = PostgreSqlDatabase.NewSchema();
        string events = PostgreSqlDatabase.NewSchema();
        string receipts = PostgreSqlDatabase.NewSchema();
        var settings = new NpgsqlConnectionStringBuilder(database.ConnectionString) { MaxPoolSize = 1 };

        await using (IDocumentStore setup = Open(AutoCreate.CreateOrUpdate))
        {
            await setup.Storage.ApplyAllConfiguredChangesToDatabaseAsync();
        }

        await using IDocumentStore store = Open(AutoCreate.None);
        var subject = new Stream<Account, Guid>(store, Account.Category, Account.FactTypes);
        _ = await subject.Initiate([new Account.Credited(Amount)], Guid.NewGuid(), CancellationToken.None);

        int? deadLetters = null;

        // Act
        DeliveryStatus failed = await subject.Deliver(subscription, (_, _) => throw new InvalidOperationException(), CancellationToken.None);
        DeliveryStatus retried = await subject.Deliver(subscription, Inspect, CancellationToken.None);
        DeliveryStatus completed = await subject.Deliver(subscription, (_, _) => Task.CompletedTask, CancellationToken.None);
        DeliveryStatus catchAll = await subject.Deliver(_all, (_, _) => Task.CompletedTask, CancellationToken.None);

        // Assert
        _ = await Assert.That(failed).IsEqualTo(DeliveryStatus.Retrying);
        _ = await Assert.That(retried).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(completed).IsEqualTo(DeliveryStatus.Idle);
        _ = await Assert.That(catchAll).IsEqualTo(DeliveryStatus.Delivered);
        _ = await Assert.That(deadLetters).IsEqualTo(0);
        _ = await Assert.That(await subject.GetDeadLetters(subscription, CancellationToken.None)).IsEmpty();

        async Task Inspect(Event message, CancellationToken token)
        {
            deadLetters = (await subject.GetDeadLetters(subscription, token)).Length;
        }

        IDocumentStore Open(AutoCreate mode)
        {
            return DocumentStore.For(options =>
            {
                options.Connection(settings.ConnectionString);
                options.DatabaseSchemaName = documents;
                options.Events.DatabaseSchemaName = events;
                options.Events.StreamIdentity = StreamIdentity.AsString;
                options.UseSystemTextJsonForSerialization(casing: casing);
                _ = options.Events.AddEventType<Fact>();
                _ = options.Schema.For<IdempotencyReceipt>();
                _ = options.Schema.For<DeliveryReceipt>().DatabaseSchemaName(receipts);
                options.AutoCreateSchemaObjects = mode;
            });
        }
    }
}