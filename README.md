# Mu [![NuGet](https://img.shields.io/nuget/v/Mu?logo=nuget)](https://www.nuget.org/packages/Mu/) [![GitHub](https://img.shields.io/github/license/MooVC/Mu)](LICENSE.md)

## Overview 

Mu is a reimagining of the [MooVC Architectural Framework](https://github.com/MooVC/MooVC.Architecture), designed to streamline the development of applications that adhere to the Domain-Driven Design (DDD) Architectural Style. Mu differentiates itself from its predecessor by placing the following principles at its core.

### Maintain Alignment with the Domain Model

Mu must ensure that engineers can faithfully represent the conceptual model of the target domain through the framework. As the domain language and understanding evolve, the framework should facilitate synchronization between the model’s expression and its implementation, ensuring changes are reflected without distortion.

### Preserve the Ubiquitous Language

Mu must ensure that the implementation remains a direct, untainted reflection of the domain’s ubiquitous language. Technical concerns should be isolated, keeping the domain model clear, intuitive, and free from jargon that obscures intent.

### Facilitate Vertical Slices

Mu must support building features as self-contained, end-to-end vertical slices. The framework should allow for capabilities to be introduced, modified, or retired without disrupting the overall architecture.

### Maximize Automation

Mu must embrace automation wherever possible, enabling engineers to concentrate on expressing the domain. The framework should streamline repetitive tasks and provide support for comprehensive automated testing to reduce overhead, increase confidence and accelerate delivery.

## Solution generation

Install `Mu.Modelling.Components` in the project that defines your model. Register the built-in visitors and navigate the model to produce files for a standalone .NET 10 solution.

```csharp
using Microsoft.Extensions.DependencyInjection;
using Mu.Modelling;
using Mu.Modelling.Components;
using GeneratedFile = MooVC.Modelling.File;

var services = new ServiceCollection();
services.AddMuComponents();
using ServiceProvider provider = services.BuildServiceProvider();
IModelNavigator navigator = provider.GetRequiredService<IModelNavigator>();

await foreach (GeneratedFile file in navigator.Navigate<GeneratedFile>(model, CancellationToken.None))
{
    string path = Path.Combine(outputDirectory, file.FullPath);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    await File.WriteAllTextAsync(path, file.Content);
}
```

Use an empty output directory. Generated projects reference their siblings using relative paths and select the Mu and Muify package versions used to build the components package. With a `Guid` identity the generated service uses Mu's built-in allocator. For other identities, implement the allocation logic in the generated `Allocator` before running the feature.

The [example model](scripts/Scaffold/Generate/Program.cs) defines an account with `Open` and `Rename`. The [consumer](scripts/Scaffold/Verify/Program.cs) composes both generated features and reads the resulting history. See [running the scaffold test](scripts/README.md) to try the example against local packages.

`Mu.Modelling.Components` includes a `Solution` visitor for the model's `Areas` node. It emits a root-level `{Company}.{Model}.slnx`, including `Model.Scope` in the name when set, such as `MooVC.Testing.Payments.Internal.slnx`. The solution contains every generated area, unit, and feature project under the `/src/` solution folder, using the same scoped project names and `src/{Project}/{Project}.csproj` paths as the project visitors. Entries are deduplicated and ordered by project name. An undefined model emits nothing; a named model without projects emits an empty solution.

## Stable Protobuf field numbers

Before changing a published type, run this command in its project with the original model.

```sh
dotnet build -t:MuMaterializeBinder -p:MuBinder=Rename
```

Commit the resulting `Rename.Binder.cs`. Muify detects the partial `IBinder` implementation and leaves that type's mapping to you. Keep the published numbers and assign new fields unused numbers. See [evolving a Protobuf contract](docs/protobuf-contracts.md) for a worked example and guidance on replaying JSON facts.

## Application composition

`IServiceCollection.AddMu()` registers the shared application services in Simple Injector: the container itself as `IServiceProvider` and singleton `IScribe` and `IScopeManager` implementations. It also configures logging and the asynchronous scoped lifestyle. `WebApplicationBuilder.BuildMu()` uses these shared registrations. `IHostApplicationBuilder.AddMu()` also reads the `Audit` and `Mediation` configuration sections into their corresponding options records to register the auditor and mediator.

Generated application extensions compose persistence and map hosted gRPC or Web API endpoints. Generated unit registrars apply the aggregate and component binders to `RuntimeTypeModel.Default`; generated feature registrars apply the request, local payload, and result/view binders, invoke custom registrars, and call their feature's `ContainerExtensions.RegisterMode`. Result/view discovery includes the nested `{Feature.Name}.Result` record and its local output types, including collection elements and nested DTOs. Generated binders require partial declarations for the type and any enclosing types; existing custom binders are preserved and registered. Empty partial results also receive a binder. Generated registrars use `BindOnce` to share mappings safely when several hosts use the same runtime model.

Projects referencing Muify that do not represent a Unit, Feature, or Host are treated as shared model libraries. Muify generates binders for their public and internal partial classes, records, and structs, including unreferenced and empty types, and exports a public `Binder` implementing `Mu.Serialization.IBinder` in the project's root namespace. Host and standalone feature application extensions discover referenced assembly binders and invoke them through `BindOnce` before feature registration. Binding is tracked per runtime model, and individual contracts are also checked before binding. Existing custom type binders are preserved; a public conventional `Binder : IBinder` replaces the generated assembly binder. Open generic, static, ref-like, file-local, and inaccessible types are excluded; nested types require partial enclosing declarations.

Generated unit registrars call `global::Mu.Persistence.Composition.ContainerExtensions.RegisterWriteStore<TAggregate, TIdentity>(container, configuration)` after binding the aggregate and before invoking custom registrars. The globally qualified static call avoids ambiguity with types and extension methods in the target project. This reads the `WriteStore` configuration section into `WriteStoreOptions` and supplies a transient `WriteStore<TAggregate, TIdentity>`, singleton `InMemoryStream<TIdentity>`, and scoped `ReflectionTransform<TAggregate>` when those services have no application registration and the default in-memory store is selected.

Generated source hint names include the namespace, for example `MooVC.Testing.Mechanics.Car.Wheel.Binder.g.cs`. This keeps files distinct when types in different namespaces share a name, including each feature's generated `Transform`.

Muify generates a public sealed partial `{Feature.Name}Options` record in the feature namespace, deriving from `Mu.Configuration.Options`. An existing direct or indirect derivation in the feature namespace, its children, or nested types suppresses generation, including derivations with a custom name.

To add configuration properties before generation, declare a partial `{Feature.Name}Options` record without a base record. Muify adds the options base while preserving the declaration's accessibility and modifiers. Non-partial declarations, incompatible type kinds, and records with another base are left unchanged. The feature itself does not need to be partial for its options to be generated.

Feature options include `Mode`, `Hosted`, and `Remote` settings. `Mode` defaults to `Hosted`, and both transport selections default to `IpcType.Grpc`. `Hosted.Grpc` configures the listening `Port` (50051), `EnableDetailedErrors` (false), and message-size limits. `Remote.Grpc` configures the service `Address` (`http://localhost:50051`), per-call `Timeout` (30 seconds), and message-size limits. Both records default to receiving at most 4 MiB and sending without a size limit; the limits are measured in bytes, and `null` disables a limit. The message limits and detailed-error defaults follow the [ASP.NET Core gRPC defaults](https://learn.microsoft.com/en-us/aspnet/core/grpc/configuration?view=aspnetcore-10.0); the 30-second timeout is Mu's configured default.

Configuration selections are string-backed records annotated with `Monify<string>`. `ModeType`, `IpcType`, `AuditorType`, `MediatorType`, `WriteStoreType`, and `AuditOperationScope` support value equality, string conversions and JSON string values. In code, use named selections such as `ModeType.Hosted` and `IpcType.WebApi`. The in-memory provider exposes its `WriteStoreType` as `InMemoryStream<TIdentity>.InMemory`. In configuration, use names such as `"Hosted"`, `"Grpc"` and `"InMemory"` instead of numeric enum values. Custom strings can represent application-specific selections, while the default mode and IPC registrations reject unsupported selections.

Muify generates `ContainerExtensions.RegisterMode`, `RegisterIpcHost`, and `RegisterIpcClient` in each feature namespace. Each extension accepts `IConfiguration` and binds the section named after the feature's options record with its trailing `Options` suffix removed: `OpenOptions` reads `Open`, and a discovered `CustomOptions` derivation reads `Custom`. Names without that suffix are retained. `RegisterMode` also accepts `Mu.Configuration.Options`; the transport extensions accept `Hosted` and `Remote` respectively. Missing sections use the feature's defaults when its options can be constructed without arguments, or core `Mu.Configuration.Options` defaults otherwise. Existing registration methods are preserved, and unsupported mode or IPC values throw `NotSupportedException`.

Custom implementations use a public static partial `ContainerExtensions` class and provide both the configuration and typed-options overloads of the method they replace. Generated calls to these methods and runtime extensions are globally qualified.

In hosted mode, `RegisterMode` registers the handler, domain service, allocator fallback, invariant and transform collections, and root before calling `RegisterIpcHost`. Each transport service is scoped and receives a conditional scoped `InMemoryMediator` registration that applies only to that service. Earlier matching conditional mediator registrations take precedence. In remote mode, the selected transport's scoped feature client is registered. Its reusable gRPC channel uses the remote settings, belongs to the container, and is disposed with it. Web API clients obtain a named `HttpClient` from `IHttpClientFactory` for each feature client scope; the scope disposes the client, while the factory pools and renews its handlers.

Select `IpcType.WebApi` to use generated JSON POST services and clients. Routes follow `/{model}/{scope...}/{area}/{unit}/{feature}`, preserving namespace spelling and omitting the company. `Hosted.WebApi` configures the listening `Port` (5000) and nullable `MaxRequestBodySize` (30,000,000 bytes). `Remote.WebApi` configures `Address` (`http://localhost:5000`), `Timeout` (30 seconds), and `MaxResponseContentBufferSize` (2,147,483,647 bytes). Configure the named client with `builder.Services.AddHttpClient(typeof(IOpenService).FullName!)` before `BuildOpen()` to supply headers, authentication, or handlers. Feature options apply the address, timeout, and buffer limit after factory configuration. Request identity, tracing, and domain validation failures survive the HTTP boundary. See [Web API transport configuration](docs/executable-features-and-hosts.md#web-api-transport) for examples.

Muify generates `Build{Feature.Name}` extensions for both `WebApplicationBuilder` and `WebApplication`. Import the feature namespace and compose a standalone feature with one call:

```csharp
await using var app = builder.BuildOpen();

await app.RunAsync();
```

The builder extension calls `BuildMu()` and composes the feature on the returned application. In hosted mode it calls the unit registrar before the feature registrar, supplies missing auditor and mediator defaults, and maps the service selected by its IPC options. Remote features register their client without local persistence or a mapped service. Registrars run once per container, so several features can share a unit. The existing `builder.BuildMu().BuildOpen()` chain remains available; verification occurs at startup after all features have been composed. `GetMuContainer()` exposes the associated container on the builder and application without resolving services from Simple Injector.

Project names support extra nodes between the model and area, such as `MooVC.Testing.Payments.Internal.Modelling.Account.Open`. Muify identifies units and features from the record matching the final namespace node and its aggregate/causal base or role attribute. Extra nodes are retained in the model scope and generated namespaces.

Generated feature project files include `<OutputType>Exe</OutputType>`; set it explicitly for handwritten executable feature projects, and Muify generates their `Program.g.cs`. A host project has a namespace ending in `.Host`, such as `MooVC.Testing.Modelling.Account.Host`, and requires no host class, record, or attribute. Host projects default to executable output and get `BuildAccount()` extensions that compose their referenced features and a generated program that builds and runs the host. Existing programs, top-level entry points, and compatible public build methods replace the corresponding generated component. See [executable features and hosts](docs/executable-features-and-hosts.md) for composition and override details.

`AddMu` attaches application services to the container so hosted registrations configure ASP.NET's service-specific gRPC limits and detailed errors and collect HTTP/2 listener ports. Features sharing a port use one listener; ports are applied at startup, with the default listener used only when no feature port or custom Kestrel configuration is supplied. A standalone container retains the service settings as `IOptions<GrpcServiceOptions<TService>>`. When building manually, call the feature registrars, `ConfigureMu()`, and `UseMu(container)`, and map endpoints with `MapGrpcService<TService>`.

For mutational features, the hosted branch of `RegisterMode` registers scoped collections of matching `IInvariant<TAggregate, TIntent>` and `ITransform<TAggregate, TFact>` implementations, including implementations in child namespaces and nested types. The generated transform is registered when no custom transform exists, and an empty invariant collection is registered when no invariants exist. Feature registrars also invoke custom `IRegistrar` implementations in the feature namespace and its children, including registrars implemented by invariants and transforms.

The hosted branch also registers a scoped `IRoot<TAggregate, TMutation>` for mutational features. A matching concrete root in the feature namespace or its children is used when available; otherwise, `Root<TAggregate, TFact, TMutation>` is registered with the feature's invariant and transform collections.

When a generated creational service uses a `Guid` identity and no custom allocator exists in the domain or feature assembly, its hosted mode registration conditionally registers a scoped `GuidAllocator`. The registration applies only to that feature's `CreationalService<TAggregate, Guid, TUseCase>`. Earlier matching conditional allocator registrations take precedence, including those installed by custom feature registrars.

The default auditor, mediator, scope manager, and scribe registrations are conditional fallbacks. Register custom implementations with `RegisterConditional` before calling the corresponding registration extension so matching custom registrations take precedence. For mediator registration through the `IServiceCollection.AddMu()` options callback, add the custom conditional registration before calling `RegisterMediator()`. Simple Injector does not allow mixing conditional and unconditional registrations for these interfaces, even when `AllowOverridingRegistrations` is enabled.

## Retrying a mutation

Generated hosted features use transactional request idempotency with both the in-memory and Marten stores. If the response is lost, resend the original request, including its `Identity` and `Proposed` timestamp. Construct a new request for a new operation.

```csharp
var request = new Open { Owner = new Owner("Ada") };
Result<Guid> first = await mediator.Execute<Open, Guid>(request, cancellationToken);
Result<Guid> retry = await mediator.Execute<Open, Guid>(request, cancellationToken);
// The retry returns the same account ID. The history contains one Opened fact.
```

A retry replays the original success or validation failures. Reusing the same key with changed input raises `IdempotencyConflictException`. Queries execute every time. Receipts persist indefinitely by default. In-memory receipts last only for the lifetime of the stream.

See [transactional request idempotency](docs/idempotency.md) for caller isolation, authorization, retention, PostgreSQL migrations and custom providers.

## Delivering committed events

The in-memory and Marten stores automatically publish every fact when its transaction commits, even when there are no policies. Implement `IPolicy<Opened, Guid>` in a hosted Open feature to react to each committed account opening. Muify registers each matching policy as an independent subscription. The host retries each subscriber separately and records a dead letter after three failed attempts by default.

For an aggregate-wide subscriber, implement `IPolicy` and call `container.RegisterPolicy<Account, Guid, ForwardAccountEvents>("accounts.broker")`. This lets an application forward published events to a broker without coupling the broker to saving an account.

New subscriptions read existing history. Marten retains progress across restarts. The in-memory store retains progress for the life of the stream. Policy writes through the same stream commit with their delivery receipt. External effects can repeat after a crash, so use a stable deduplication key.

See [reliable event publication and policy execution](docs/event-delivery.md) for a sample policy, stable subscription names, retries and dead-letter recovery.

## PostgreSQL persistence with Marten

Install `Mu.Infrastructure.Persistence.Marten` alongside the matching version of `Mu`. The provider supports .NET 10 and 11. Supply a PostgreSQL connection string through `ConnectionStrings__Accounts` or your application's configuration provider. For the generated account feature, register persistence before building the application.

```csharp
using JasperFx.Events;
using Marten;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using MooVC.Testing.Modelling.Account;
using MooVC.Testing.Modelling.Account.Open;
using Mu.Composition;
using Mu.Infrastructure.Persistence.Marten.Composition;

WebApplicationBuilder builder = WebApplication.CreateBuilder();
string connection = builder.Configuration.GetConnectionString("Accounts")
    ?? throw new InvalidOperationException("Set ConnectionStrings__Accounts.");

await using IDocumentStore documents = DocumentStore.For(options =>
{
    options.Connection(connection);
    options.Events.StreamIdentity = StreamIdentity.AsString;
    _ = options.Events.AddEventType<Mu.Infrastructure.Persistence.Marten.Fact>();
    _ = options.Schema.For<Mu.Infrastructure.Persistence.Marten.IdempotencyReceipt>();
    _ = options.Schema.For<Mu.Infrastructure.Persistence.Marten.DeliveryReceipt>();
});

builder.Configuration["WriteStore:Type"] = "Marten";
builder.AddMu().RegisterMarten<Account, Guid>(
    documents,
    "accounts",
    new Dictionary<string, Type> { ["opened-v1"] = typeof(Opened) });

await using WebApplication application = builder.BuildOpen();
await application.RunAsync();
```

The application owns the Marten document store. Share it across operations and dispose it after the host stops. Use a separate Marten store or schema if an existing event store uses GUID keys. Register each aggregate once, with its own stable category and all the facts it may replay. For example, add `["renamed-v1"] = typeof(Renamed)` when the account gains a rename feature.

- **Provider selection.** The default is in-memory storage. Setting `WriteStore:Type` to an external name disables the in-memory fallback for generated stores. The setting alone cannot install a provider. Supply `RegisterMarten` or another explicit registration for every affected aggregate. For a mixed application, leave the default in place and explicitly register only the aggregates that need PostgreSQL.
- **Stream identity.** A string key combines the category and the identity's JSON representation. Keep the category and identity encoding stable. For custom identity types, pass a deterministic `conversion` to `RegisterMarten`. Equal IDs must serialize identically. Payload options are independent of stream keys. The default identity is reserved for queries across a category.
- **Fact compatibility.** Each Marten event stores a `Mu.Infrastructure.Persistence.Marten.Fact` with a stable alias, a shared batch timestamp and a JSON payload. Muify generates the JSON constructor that preserves `Identity` and `Proposed`. Handwritten facts must preserve both values too. Keep aliases stable across CLR renames and register readers for old payloads before deploying a schema change. An unknown alias fails replay. You can pass `JsonSerializerOptions` to `RegisterMarten` for custom converters.
- **Concurrency.** A save appends all pending facts in one transaction. Duplicate creation and stale writes raise `StreamConcurrencyException`. Reload and re-evaluate the command on conflict. A save with no pending facts returns the existing revision.

The [generated feature test](src/Mu.Infrastructure.Persistence.Marten.Tests/Composition/ContainerExtensionsTests/WhenRegisterMartenIsCalled.Hosting.cs) demonstrates the full path through the mediator and a second Marten store.

### Running the persistence tests

The default `dotnet test --solution Mu.slnx` run needs no Docker or database. It includes the Marten provider's unit tests. The PostgreSQL tests use TUnit's `[Explicit]` attribute and the `Integration` category. The CI workflow runs them in a separate step on branch pushes. Pull request, scheduled and release runs use the default suite.

To run the PostgreSQL tests locally with a Docker-compatible runtime, select the category explicitly. Testcontainers starts PostgreSQL 17 and disposes it when the run finishes.

```sh
dotnet test --project src/Mu.Infrastructure.Persistence.Marten.Tests/Mu.Infrastructure.Persistence.Marten.Tests.csproj --treenode-filter "/*/*/*/*[Category=Integration]" --zero-tests-policy strict
```

To run the same command without Docker, set `MU_TEST_POSTGRES` to a **disposable** PostgreSQL database connection string. The tests create isolated schemas and exercise database constraints. Discard that database after testing.

## Aggregate revisions

`IWriteStore.Get` reads up to and including the requested revision. Use `ulong.MaxValue` to read the latest state. An aggregate's `Revision` reflects the last persisted fact replayed, even when the requested upper bound is higher. Pending facts are excluded.

To update an account, use the revision you read as the expected version. For example, the generated `Rename` request accepts a target directly.

```csharp
var rename = new Rename
{
    DisplayName = "New name",
    Target = new Reference<Guid>(accountId, account.Revision.Number),
};
```

A successful transition returns the revision committed by `IWriteStore.Save`. The in-memory stream rejects stale appends and a target beyond the current revision fails validation. Each persisted fact advances the revision once. Reload to obtain the new immutable aggregate after saving.

Custom stores must implement `Save` with a return type of `Task<Revision>`. Return the revision number and commit time of the last fact written. If there are no pending facts, return the aggregate's existing revision without writing to the stream.

## In-memory mediation

Import `Mu.Communications.Mediation.Composition` and call `container.RegisterMediator()` to register `InMemoryMediator` as a scoped implementation of `IMediator`. You can supply `MediationOptions` directly or pass an `IConfiguration` that contains a `Mediation` section. Missing options use `MediationOptions.Default`, whose `Type` is `MediatorType.InMemory`. Configure an asynchronous scoped lifestyle, a logger, and an `IServiceProvider` when using the extension with a standalone container. Mediator instances are shared within a scope and differ between scopes.

## In-memory auditing

For development and testing, import `Mu.Auditing.Composition` and call `container.RegisterAuditor()` to register `InMemoryAuditor` as a singleton implementation of `IAuditor`. You can supply `AuditOptions` directly or pass an `IConfiguration` that contains an `Audit` section. Missing options use `AuditOptions.Default`, whose `Type` is `AuditorType.InMemory`.

`Capture` returns a unique audit identity for each message; `Complete` stores its typed outcome and `Fail` stores the exception. Its `Entries` property returns an immutable snapshot containing each identity, captured message, outcome, and failure cause. Pending entries have no outcome or cause. Unknown identities and repeated completion or failure are rejected, and canceled operations leave entries unchanged. Entries remain in memory for the lifetime of the auditor instance.

# Key Changes

## Removal of GUID as the Global Identifier for Aggregates

The global identifier for an Aggregate is no longer constrained to a GUID, allowing for an Aggregate to utilize an identifier type that serves as a more clean expression of the domain.

This change aligns with:

[Preserve the Ubiquitous Language](#preserve-the-ubiquitous-language)

## Promotion of Immutability

The Aggregate type is now immutable, with state changes projected outside of its scope.

This change aligns with:

[Facilitate Vertical Slices](#facilitate-vertical-slices)

## Renaming of Expressions of Intent and Consequence

The concepts of a Command, Domain Event, Result, and Query have been decomposed and rearranged to better reflect their nature. Commands and Queries are now considered a UseCase. Usecases are divided into two categories, Mutational and NonMutational. Mutational usecases are further subdivided as Creational and Transitional. Finally, Domain Events are now known as Facts.

```mermaid
classDiagram

    namespace Private {

        class Causal {
            <<abstract>>
        }

        class Creational {
            <<abstract>>
        }
        
        class Fact {
            <<abstract>>
        }

        class Mutational {
            <<abstract>>
        }

        class NonMutational {
            <<abstract>>
        }

        class Query {
            <<abstract>>
        }

        class Transitional {
            <<abstract>>
        }
        
        class UseCase {
            <<abstract>>
        }

    }

    namespace Public {

        class Creational_TAggregate_ ["Creational&lt;TAggregate&gt;"] {
            <<abstract>>
        }
        
        class Fact_TAggregate_ ["Fact&lt;TAggregate&gt;"] {
            <<abstract>>
        }

        class Query_TAggregate_ ["Query&lt;TAggregate&gt;"] {
            <<abstract>>
        }

        class Transitional_TAggregate_TIdentity_ ["Transitional&lt;TAggregate,TIdentity&gt;"] {
            <<abstract>>
        }

    }

    namespace Example {
        
        class Get {
            <<sealed>>
        }

        class Register {
            <<sealed>>
        }

        class Registered {
            <<sealed>>
        }

        class Unregister {
            <<sealed>>
        }
        
        class Unregistered {
            <<sealed>>
        }

    }    

    Causal <|-- Fact
    Causal <|-- UseCase
    Creational <|-- Creational_TAggregate_
    Creational_TAggregate_ <|-- Register
    Fact <|-- Fact_TAggregate_ 
    Fact_TAggregate_ <|-- Registered
    Fact_TAggregate_ <|-- Unregistered
    Mutational <|-- Creational
    Mutational <|-- Transitional
    NonMutational <|-- Query
    Query <|-- Query_TAggregate_
    Query_TAggregate_ <|-- Get
    Transitional <|-- Transitional_TAggregate_TIdentity_ 
    Transitional_TAggregate_TIdentity_ <|-- Unregister
    UseCase <|-- Mutational
    UseCase <|-- NonMutational

    style Causal fill:#f9f9f9,stroke:#369,stroke-width:2px,color:#000,stroke-dasharray: 5 5    

    style UseCase fill:#fff6ff,stroke:#369,stroke-width:2px,color:#000,stroke-dasharray: 5 5    

    style NonMutational fill:#9d9,stroke:#6f6,stroke-width:2px,color:#000,stroke-dasharray: 5 5    
    style Query fill:#9d9,stroke:#6f6,stroke-width:2px,color:#000,stroke-dasharray: 5 5    
    style Query_TAggregate_ fill:#9d9,stroke:#6f6,stroke-width:2px,color:#000,stroke-dasharray: 5 5    
    style Get fill:#9d9,stroke:#6f6,stroke-width:2px,color:#000,stroke-dasharray: 5 5    

    style Mutational fill:#9cf,stroke:#369,stroke-width:2px,color:#000,stroke-dasharray: 5 5
    
    style Creational fill:#9ff,stroke:#369,stroke-width:2px,color:#000,stroke-dasharray: 5 5
    style Creational_TAggregate_ fill:#9ff,stroke:#369,stroke-width:2px,color:#000,stroke-dasharray: 5 5
    style Register fill:#9ff,stroke:#369,stroke-width:2px,color:#000,stroke-dasharray: 5 5

    style Transitional fill:#6cf,stroke:#369,stroke-width:2px,color:#000,stroke-dasharray: 5 5
    style Transitional_TAggregate_TIdentity_ fill:#6cf,stroke:#369,stroke-width:2px,color:#000,stroke-dasharray: 5 5
    style Unregister fill:#6cf,stroke:#369,stroke-width:2px,color:#000,stroke-dasharray: 5 5
    
    style Fact fill:#ffb,stroke:#663,stroke-width:2px,color:#000,stroke-dasharray: 5 5
    style Fact_TAggregate_ fill:#ffb,stroke:#663,stroke-width:2px,color:#000,stroke-dasharray: 5 5
    style Registered fill:#ffb,stroke:#663,stroke-width:2px,color:#000,stroke-dasharray: 5 5
    style Unregistered fill:#ffb,stroke:#663,stroke-width:2px,color:#000,stroke-dasharray: 5 5
```

This change aligns with:

[Preserve the Ubiquitous Language of the Domain](#preserve-the-ubiquitous-language)
[Maximize Automation](#maximize-automation)

## Separation of IPC from Expressions of Intent and Consequence

Command, Domain Event, Result, and Query all derived from Message, a mechanism that facilitates IPC. The IPC elements have now been extracted and decomposed, with the relationship between the communications mechanism and the expresssion of intent and consequence more clearly defined. Usecases are considered synchronous communications, expressed through an an Intent and observed through an Outcome. Events are considered asynchronous communications, correlating a Fact with its Origin and the time is was deemed to have happened. 

```mermaid
classDiagram

    namespace Private {

        class Asynchronous {
            <<abstract>>
        }
        
        class Message {
            <<abstract>>
        }

        class Synchronous {
            <<abstract>>
        }

    }

    namespace Public {

        class Event ["Event&lt;TAggregate,TFact,TIdentity&gt;"] {
            <<sealed>>
        }

        class Intent ["Intent&lt;TUseCase&gt;"] {
            <<sealed>>
        }
        
        class Outcome ["Outcome&lt;T&gt;"] {
            <<sealed>>
        }

    }

    Message <|-- Asynchronous
    Message <|-- Synchronous
    Synchronous <|-- Intent
    Synchronous <|-- Outcome
    Asynchronous <|-- Event

    style Asynchronous fill:#9cf,stroke:#369,stroke-width:2px,color:#000,stroke-dasharray: 5 5
    style Event fill:#9cf,stroke:#369,stroke-width:2px,color:#000,stroke-dasharray: 5 5
    style Intent fill:#9d9,stroke:#6f6,stroke-width:2px,color:#000,stroke-dasharray: 5 5    
    style Message fill:#fff6ff,stroke:#369,stroke-width:2px,color:#000,stroke-dasharray: 5 5    
    style Outcome fill:#9d9,stroke:#6f6,stroke-width:2px,color:#000,stroke-dasharray: 5 5    
    style Synchronous fill:#9d9,stroke:#6f6,stroke-width:2px,color:#000,stroke-dasharray: 5 5    
```

This change aligns with:

[Preserve the Ubiquitous Language](#preserve-the-ubiquitous-language)
