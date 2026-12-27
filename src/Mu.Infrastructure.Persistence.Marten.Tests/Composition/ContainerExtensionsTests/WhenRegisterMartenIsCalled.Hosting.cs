namespace Mu.Infrastructure.Persistence.Marten.Composition.ContainerExtensionsTests;

using global::Marten;
using Microsoft.AspNetCore.Builder;
using MooVC.Testing.Modelling.Account;
using MooVC.Testing.Modelling.Account.Open;
using Mu.Communications.Mediation;
using Mu.Composition;
using Mu.Persistence;
using SimpleInjector;
using SimpleInjector.Lifestyles;
using GeneratedAccount = MooVC.Testing.Modelling.Account.Account;

public sealed partial class WhenRegisterMartenIsCalled
{
    private const string GeneratedCategory = "generated-accounts";

    private static readonly IReadOnlyDictionary<string, Type> _generatedAliases = new Dictionary<string, Type> { ["opened-v1"] = typeof(Opened) };

    [Test]
    public async Task GivenGeneratedOpenFeatureThenCommitsAndReloadsItsFactFromPostgreSql()
    {
        // Arrange
        var owner = new Owner("Ada");
        string schema = PostgreSqlDatabase.NewSchema();
        await using IDocumentStore documents = database.OpenStore(schema);
        await using WebApplication application = BuildHost(documents, out Container container);
        using Scope scope = AsyncScopedLifestyle.BeginScope(container);
        IMediator mediator = container.GetInstance<IMediator>();

        // Act
        Result<Guid> result = await mediator.Execute<Open, Guid>(new Open { Owner = owner }, CancellationToken.None);
        IWriteStore<GeneratedAccount, Guid> store = container.GetInstance<IWriteStore<GeneratedAccount, Guid>>();
        GeneratedAccount? account = await store.Get(result.Value, ulong.MaxValue, CancellationToken.None);
        await using IDocumentStore reader = database.OpenStore(schema);
        var persisted = new Stream<GeneratedAccount, Guid>(reader, GeneratedCategory, _generatedAliases);

        // Assert
        _ = await Assert.That(result.IsSuccessful).IsTrue();
        _ = await Assert.That(account!.Owner).IsEqualTo(owner);
        _ = await Assert.That((await persisted.Find(new(Identity: result.Value), CancellationToken.None)).Single().Fact).IsTypeOf<Opened>();
    }

    [Test]
    public async Task GivenRetriedGeneratedOpenAfterRestartThenReplaysTheIdentityAndRejectsADifferentOwner()
    {
        // Arrange
        var request = new Open { Owner = new Owner("Ada") };
        Open changed = request with { Owner = new Owner("Grace") };
        string schema = PostgreSqlDatabase.NewSchema();
        Result<Guid> first;

        await using (IDocumentStore documents = database.OpenStore(schema))
        await using (WebApplication application = BuildHost(documents, out Container container))
        using (Scope scope = AsyncScopedLifestyle.BeginScope(container))
        {
            IMediator original = container.GetInstance<IMediator>();
            first = await original.Execute<Open, Guid>(request, CancellationToken.None);
        }

        // Act
        await using IDocumentStore restarted = database.OpenStore(schema);
        await using WebApplication host = BuildHost(restarted, out Container current);
        using Scope active = AsyncScopedLifestyle.BeginScope(current);
        IMediator mediator = current.GetInstance<IMediator>();
        Result<Guid> replay = await mediator.Execute<Open, Guid>(request, CancellationToken.None);

        IdempotencyConflictException? conflict = await Assert.ThrowsAsync<IdempotencyConflictException>(() =>
            mediator.Execute<Open, Guid>(changed, CancellationToken.None));

        var persisted = new Stream<GeneratedAccount, Guid>(restarted, GeneratedCategory, _generatedAliases);

        // Assert
        _ = await Assert.That(replay.Value).IsEqualTo(first.Value);
        _ = await Assert.That(conflict?.Identity).IsEqualTo(request.Identity);
        _ = await Assert.That(await persisted.Find(new(), CancellationToken.None)).HasSingleItem();
    }

    private static WebApplication BuildHost(IDocumentStore documents, out Container container)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration["WriteStore:Type"] = "Marten";
        container = builder.AddMu();
        _ = container.RegisterMarten<GeneratedAccount, Guid>(documents, GeneratedCategory, _generatedAliases);
        WebApplication application = builder.BuildOpen();
        container.Verify();

        return application;
    }
}