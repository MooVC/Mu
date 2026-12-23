using Acme.Bank.Customers.Account;
using Acme.Bank.Customers.Account.Open;
using Acme.Bank.Customers.Account.Rename;
using Microsoft.AspNetCore.Builder;
using Mu;
using Mu.Communications.Mediation;
using Mu.Composition;
using Mu.Modelling.State;
using Mu.Persistence;
using SimpleInjector;
using SimpleInjector.Lifestyles;

const string InitialName = "Original";
const string UpdatedName = "Renamed";

// Compose the generated features in one host, without opening a network listener.
await using WebApplication application = WebApplication.CreateBuilder().BuildOpen().BuildRename();
Container container = application.GetMuContainer()!;
container.Verify();
using Scope scope = AsyncScopedLifestyle.BeginScope(container);
IMediator mediator = container.GetInstance<IMediator>();
IWriteStore<Account, Guid> store = container.GetInstance<IWriteStore<Account, Guid>>();

Result<Guid> opened = await mediator.Execute<Open, Guid>(new Open { DisplayName = InitialName }, CancellationToken.None);

var rename = new Rename
{
    DisplayName = UpdatedName,
    Target = new Reference<Guid>(opened.Value, 1),
};

Result<Revision> renamed = await mediator.Execute<Rename, Revision>(rename, CancellationToken.None);
Account? original = await store.Get(opened.Value, 1, CancellationToken.None);
Account? updated = await store.Get(opened.Value, 2, CancellationToken.None);

if (renamed.Value.Number != 2 || original?.DisplayName != InitialName || updated?.DisplayName != UpdatedName)
{
    throw new InvalidOperationException("Expected Rename to commit revision 2 and preserve both account names in history.");
}

Revision unchanged = await store.Save(updated, opened.Value, CancellationToken.None);

if (unchanged != renamed.Value)
{
    throw new InvalidOperationException("Saving an unchanged account should return the revision committed by Rename.");
}

Console.WriteLine("Passed Open, Rename, historical reads and an unchanged Save with the generated account projects.");