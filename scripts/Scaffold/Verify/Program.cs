using System.Text.Json;
using Acme.Bank.Customers.Account;
using Acme.Bank.Customers.Account.Open;
using Acme.Bank.Customers.Account.Rename;
using Microsoft.AspNetCore.Builder;
using Mu;
using Mu.Communications.Mediation;
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;
using Mu.Composition;
using Mu.Modelling.Behavior;
using Mu.Modelling.State;
using Mu.Persistence;
using ProtoBuf.Meta;
using SimpleInjector;
using SimpleInjector.Lifestyles;

const string InitialName = "Original";
const string UpdatedName = "Renamed";

// Required constructor parameters are checked without rejecting an omitted middle name.
try
{
    _ = new Owner(FirstName: null!, MiddleName: null);
    throw new InvalidOperationException("The generated owner accepted a missing first name.");
}
catch (ArgumentNullException error) when (error.ParamName == nameof(Owner.FirstName))
{
}

var (firstName, middleName) = new Owner(FirstName: InitialName, MiddleName: null);

if (firstName != InitialName || middleName is not null)
{
    throw new InvalidOperationException("The generated owner changed its positional arguments.");
}

// Compose the generated features in one host, without opening a network listener.
WebApplicationBuilder builder = WebApplication.CreateBuilder();
Container container = builder.AddMu();
var policy = new RecordRename();
container.RegisterInstance(policy);
await using WebApplication application = builder.BuildOpen().BuildRename();
container.Verify();
using Scope scope = AsyncScopedLifestyle.BeginScope(container);
IMediator mediator = container.GetInstance<IMediator>();
IWriteStore<Account, Guid> store = container.GetInstance<IWriteStore<Account, Guid>>();

var fields = RuntimeTypeModel.Default[typeof(Rename)].GetFields().ToDictionary(field => field.Name, field => field.FieldNumber);

if (fields[nameof(Rename.DisplayName)] != 4 || fields[nameof(Rename.Target)] != 5 || fields[nameof(Rename.Address)] != 6)
{
    throw new InvalidOperationException("The generated binder changed published Rename field numbers.");
}

const string historical = """
    {
      "DisplayName": "Original",
      "Identity": "01234567-89ab-cdef-0123-456789abcdef",
      "Proposed": "2026-12-27T11:00:00+00:00"
    }
    """;

Renamed previous = JsonSerializer.Deserialize<Renamed>(historical)!;

if (previous.Address is not null || previous.DisplayName != InitialName
    || previous.Identity != Guid.Parse("01234567-89ab-cdef-0123-456789abcdef")
    || previous.Proposed != new DateTimeOffset(2026, 12, 27, 11, 0, 0, TimeSpan.Zero))
{
    throw new InvalidOperationException("The generated Renamed fact no longer reads its original payload.");
}

var open = new Open { DisplayName = InitialName };
Result<Guid> opened = await mediator.Execute<Open, Guid>(open, CancellationToken.None);
Result<Guid> repeated = await mediator.Execute<Open, Guid>(open with { }, CancellationToken.None);

if (repeated.Value != opened.Value)
{
    throw new InvalidOperationException("Retrying Open allocated a second account.");
}

var rename = new Rename
{
    DisplayName = UpdatedName,
    Target = new Reference<Guid>(opened.Value, 1),
};

Result<Revision> renamed = await mediator.Execute<Rename, Revision>(rename, CancellationToken.None);
Result<Revision> replay = await mediator.Execute<Rename, Revision>(rename with { }, CancellationToken.None);

if (replay.Value != renamed.Value)
{
    throw new InvalidOperationException("Retrying Rename changed the committed revision.");
}

try
{
    _ = await mediator.Execute<Rename, Revision>(rename with { DisplayName = InitialName }, CancellationToken.None);
    throw new InvalidOperationException("Rename accepted a different payload under a committed request identity.");
}
catch (IdempotencyConflictException conflict) when (conflict.Identity == rename.Identity)
{
}

Account? original = await store.Get(opened.Value, 1, CancellationToken.None);
Account? updated = await store.Get(opened.Value, ulong.MaxValue, CancellationToken.None);

if (renamed.Value.Number != 2 || original?.DisplayName != InitialName || updated?.DisplayName != UpdatedName)
{
    throw new InvalidOperationException("Expected Rename to commit revision 2 and preserve both account names in history.");
}

Revision unchanged = await store.Save(updated, opened.Value, CancellationToken.None);

if (unchanged != renamed.Value)
{
    throw new InvalidOperationException("Saving an unchanged account should return the revision committed by Rename.");
}

IDispatcher dispatcher = container.GetInstance<IDispatcher>();
int attempts = await dispatcher.Dispatch(CancellationToken.None);
int redelivered = await dispatcher.Dispatch(CancellationToken.None);

if (attempts != 1 || redelivered != 0 || policy.Calls != 1
    || policy.Last?.Origin != new Reference<Guid>(opened.Value, 2)
    || policy.Last.Fact.DisplayName != UpdatedName)
{
    throw new InvalidOperationException("Expected one generated policy delivery for the committed rename.");
}

// Open had no policy. A late subscriber can still read both commits, including Opened.
var audit = new Subscription("accounts.audit", typeof(Fact<Account>));
var published = new List<Event>();
IDeliveryStore delivery = store.Delivery!;

for (int index = 0; index < 3; index++)
{
    _ = await delivery.Deliver(audit, (@event, _) =>
    {
        published.Add(@event);

        return Task.CompletedTask;
    }, CancellationToken.None);
}

if (published is not [Event<Opened, Guid> creation, Event<Renamed, Guid> transition]
    || creation.Origin != new Reference<Guid>(opened.Value, 1)
    || transition.Origin != policy.Last.Origin
    || transition.Fact.Identity != policy.Last.Fact.Identity)
{
    throw new InvalidOperationException("The audit subscription did not receive exactly the two published account events.");
}

Console.WriteLine("Passed automatic publication, independent generated policy delivery, constructor guards, Protobuf evolution, historical fact deserialization, Open and Rename retries, conflicting reuse, historical reads and an unchanged Save with the generated account projects.");