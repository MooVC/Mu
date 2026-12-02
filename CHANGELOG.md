# Changelog

All notable changes to Mu will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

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