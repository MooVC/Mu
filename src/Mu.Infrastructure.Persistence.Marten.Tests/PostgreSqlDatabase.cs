namespace Mu.Infrastructure.Persistence.Marten;

using global::Marten;
using JasperFx.Events;
using Testcontainers.PostgreSql;
using TUnit.Core.Interfaces;

public sealed class PostgreSqlDatabase : IAsyncInitializer, IAsyncDisposable
{
    private PostgreSqlContainer? _container;

    internal string ConnectionString { get; private set; } = string.Empty;

    public async ValueTask DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }

    public async Task InitializeAsync()
    {
        string? database = Environment.GetEnvironmentVariable("MU_TEST_POSTGRES");

        if (!string.IsNullOrWhiteSpace(database))
        {
            ConnectionString = database;

            return;
        }

        _container = new PostgreSqlBuilder("postgres:17-alpine").Build();
        await _container.StartAsync();
        ConnectionString = _container.GetConnectionString();
    }

    internal static string NewSchema()
    {
        return $"mu_{Guid.NewGuid():N}";
    }

    internal IDocumentStore OpenStore(string? schema = null)
    {
        return DocumentStore.For(options =>
        {
            options.Connection(ConnectionString);
            options.DatabaseSchemaName = schema ?? NewSchema();
            options.Events.StreamIdentity = StreamIdentity.AsString;
        });
    }
}