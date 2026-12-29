# Changelog

All notable changes to Mu will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Changed

- Updated `Fluentify` to `4.0.0` and `Graphify`, `Monify` and `Valuify` to `2.0.0`. Generated projects with modelled lists now use Monify 2.0.0 and require Visual Studio 2026 18.6 or .NET SDK 10.0.300 or later.

## [0.4.0] - 2026-12-28

Mu 0.4.0 gives each committed fact an event that policies can consume independently. Hosted mutations can replay the original result after a lost response. Muify also lets you save a generated Protobuf binder before changing a published contract.

### Added

- [Automatic event publication](https://github.com/MooVC/Mu/blob/0.4.0/docs/event-delivery.md) for every fact committed by the in-memory and Marten providers. Typed and aggregate-wide subscribers can start after a commit and track progress independently.
- Muify registers each matching `IPolicy<TFact, TIdentity>` as an independent subscription for hosted mutations. Failed deliveries support retries and dead-letter recovery. Successful policy writes through the same stream commit with their delivery receipt.
- [Transactional request idempotency](https://github.com/MooVC/Mu/blob/0.4.0/docs/idempotency.md) for hosted creations and transitions. The in-memory and Marten providers commit facts and the replayable result together. Retries reuse the original identity, revision or validation failures.
- `IdempotencyOptions` supports stable operation names, trusted caller scopes and configurable retention. Custom stores can opt in through `IIdempotencyStore`.
- Generated clients surface conflicting request reuse as `IdempotencyConflictException` over both Web API and gRPC.
- Muify's `MuMaterializeBinder` build target saves a generated `IBinder` as an editable partial C# file. Use it before changing a published Protobuf contract to keep existing field numbers stable.
- Compatibility tests exercise generated gRPC clients and servers across versions, a packaged model upgrade, and replay of historical PostgreSQL facts through Marten.

### Changed

- Upgraded the MooVC packages to 11.0.0 and moved the runtime, modelling libraries and generated code to Light.GuardClauses 15.1.0.
- Public methods and constructors now check required arguments before using them. Missing dependencies fail at construction. Invalid default values and blank strings can raise more specific subclasses of `ArgumentException`.
- Runtime, modelling and generated guards now include messages from class-specific resources. Model conversions identify the public parameter in `ArgumentNullException.ParamName`.
- The in-memory stream now rejects empty initial batches and requires a positive revision when appending, matching Marten.
- Publishing a batch containing a null event now fails before any event in that batch is written.

### Fixed

- Starting multiple generated hosts against one Protobuf runtime model reuses the existing contract bindings.
- Generated requests and facts support optional reference fields in projects that treat nullable annotation warnings as errors.

### Upgrading from 0.3.0

- Update all Mu packages, including Muify, to 0.4.0 and rebuild your application. Review any exception handling that depends on exact guard exception types.
- Before editing a published Protobuf model, [save its existing binder](https://github.com/MooVC/Mu/blob/0.4.0/docs/protobuf-contracts.md). Preserve its field numbers and wire types when adding fields.
- For Marten deployments using explicit migrations, include `IdempotencyReceipt` and `DeliveryReceipt` in the [database mappings](https://github.com/MooVC/Mu/blob/0.4.0/README.md#postgresql-persistence-with-marten) and apply the schema changes before starting the host.
- Reuse the original request identity and payload on retries. Authorize each attempt before replay, and scope requests to the trusted caller and tenant.
- New subscriptions start at the beginning of retained history. Keep subscription names stable across renames and use the fact identity to deduplicate external effects such as sending email.

## [0.3.0] - 2026-12-27

Mu 0.3.0 adds PostgreSQL event storage through Marten. You can choose a stream for each aggregate, so applications can adopt durable storage one aggregate at a time.

### Added

- [Mu.Infrastructure.Persistence.Marten](https://www.nuget.org/packages/Mu.Infrastructure.Persistence.Marten/0.3.0) provides atomic batch writes, optimistic concurrency and historical reads. Stable fact aliases let you replay stored events after renaming a CLR type.
- Use `RegisterStream<TAggregate, TIdentity>` to supply a stream for an aggregate and `Event.FromFact` to reconstruct a typed event in a custom provider.
- PostgreSQL integration tests exercise generated features, replay after reopening the store, competing writers and transaction rollback. CI runs them with Testcontainers on branch pushes. The default local test suite requires no Docker runtime.
- Expanded XML documentation for the persistence, modelling, hosting and source generation APIs.

### Upgrading from 0.2.0

- **Breaking change.** Replace `WriteStoreType.InMemory` in C# with `InMemoryStream<TIdentity>.InMemory` using your aggregate's identity type. Rebuild consumers. The configuration value `"InMemory"` remains valid and is still the default.
- An external `WriteStore:Type` now requires explicit registration for each affected aggregate. For PostgreSQL, configure Marten with string stream keys, call `RegisterMarten<TAggregate, TIdentity>` and assign a stable category and fact aliases. See the [Marten setup example](https://github.com/MooVC/Mu/blob/0.3.0/README.md#postgresql-persistence-with-marten).
- Duplicate stream creation and conflicting revisions raise `StreamConcurrencyException`. Existing handlers for `InvalidOperationException` still catch these conflicts.
- Muify now pins the Roslyn API packages to 5.0.0 for compatibility with Visual Studio 2026 18.0.

## [0.2.0] - 2026-12-23

### Fixed

- Replaying an aggregate restores the last event's revision and commit time. Subsequent transitions append to the existing stream and report the committed revision, including multi-fact writes.
- Generated projects reference their sibling projects and matching Mu and Muify packages. Creation and transition requests use generic fact attributes and support Muify's generated constructors.
- Protobuf contracts are defined on concrete event, intent and outcome types. The abstract `Message` and `Event` bases no longer declare an incomplete serialization hierarchy. Existing concrete field numbers are unchanged.

### Added

- Read the persisted revision through `Aggregate.Revision` and construct a transition target with `new Reference<TIdentity>(identity, revision)`.
- Register the solution and source visitors with `AddMuComponents()` and verify the resulting application against local packages with `scripts/Test-Scaffold.ps1`.

### Changed

- **Breaking change.** `IWriteStore.Save` now returns `Task<Revision>`. Custom stores must return the last committed revision or the existing revision when there are no pending facts. Rebuild consumers against the updated contract.

### Security

- Updated the standalone `System.Text.Json` dependency to 11.0.1 for [CVE-2026-128145](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) and [CVE-2026-136570](https://github.com/advisories/GHSA-mr7c-36pq-2g89).

## [0.1.0] - 2026-12-02

### Added

- **Domain modelling:** Aggregates, strongly typed identities, aggregate references, entities, value objects, and collection definitions.
- **Explicit use cases:** Creational and transitional operations, queries, domain facts, and typed results, with domain intent kept separate from transport messages.
- **Declarative models and scaffolding:** Fluent models organized into scopes, areas, units, and features, with generation of solution files, projects, and domain components.
- **Muify source generation:** Automatic generation of base types, constructors, facts, transforms, service contracts, services, registrars, and feature options while preserving custom implementations.
- **Compiler diagnostics:** Modelling checks for unit and identity declarations and aggregate and feature constructor requirements.
- **Domain integrity:** Reusable specifications and invariants, validation results, customizable transformations, and identity allocation.
- **Event-stream persistence:** Fact-based aggregate persistence and rehydration by revision, with an in-memory stream and replaceable storage contracts.
- **Request mediation:** Typed handlers and services with scoped in-memory dispatch and support for application-specific implementations.
- **gRPC and Web API communication:** Generated clients and services for code-first gRPC and HTTP/JSON, with configurable hosted and remote operation, cancellation, and transport settings.
- **Application composition:** Standalone feature executables and composed hosts, with Simple Injector registrations, scoped lifetimes, configuration binding, and replaceable service defaults.
- **Serialization:** Generated protobuf binders for domain models, requests, results, views, and shared contracts, plus JSON constructors that restore identity, revision, and causal metadata.
- **Auditing:** Scoped capture of messages, outcomes, and failures, with an in-memory auditor and extensible auditing contracts.
- **Causation and correlation:** Ambient tracing across nested use cases and transport boundaries, with disposable scopes that restore the previous execution context.