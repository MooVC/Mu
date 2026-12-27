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
    [Test]
    public async Task GivenGeneratedOpenFeatureThenCommitsAndReloadsItsFactFromPostgreSql()
    {
        // Arrange
        const string category = "generated-accounts";
        var owner = new Owner("Ada");
        var aliases = new Dictionary<string, Type> { ["opened-v1"] = typeof(Opened) };
        string schema = PostgreSqlDatabase.NewSchema();
        await using IDocumentStore documents = database.OpenStore(schema);
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration["WriteStore:Type"] = "Marten";
        Container container = builder.AddMu();
        _ = container.RegisterMarten<GeneratedAccount, Guid>(documents, category, aliases);
        await using WebApplication application = builder.BuildOpen();
        container.Verify();
        using Scope scope = AsyncScopedLifestyle.BeginScope(container);
        IMediator mediator = container.GetInstance<IMediator>();

        // Act
        Result<Guid> result = await mediator.Execute<Open, Guid>(new Open { Owner = owner }, CancellationToken.None);
        IWriteStore<GeneratedAccount, Guid> store = container.GetInstance<IWriteStore<GeneratedAccount, Guid>>();
        GeneratedAccount? account = await store.Get(result.Value, ulong.MaxValue, CancellationToken.None);
        await using IDocumentStore reader = database.OpenStore(schema);
        var persisted = new Stream<GeneratedAccount, Guid>(reader, category, aliases);

        // Assert
        _ = await Assert.That(result.IsSuccessful).IsTrue();
        _ = await Assert.That(account!.Owner).IsEqualTo(owner);
        _ = await Assert.That((await persisted.Find(new(Identity: result.Value), CancellationToken.None)).Single().Fact).IsTypeOf<Opened>();
    }
}