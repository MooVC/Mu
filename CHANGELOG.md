# Changelog
All notable changes to Mu will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

- Align Muify's guard dependency with companion generators to prevent source generation failures in shared compiler sessions.
- Keep Muify's immutable collections dependency compatible with Visual Studio's Roslyn host so feature generation produces domain events such as `Opened` in the editor.
- Generate root-level SLNX solution files from the model, including scoped area, unit, and feature projects with deterministic ordering and deduplicated paths.
- Replace configuration selection enums with string-backed `Monify<string>` records and public static readonly instances, preserving named selections in configuration and JSON while allowing custom string values.
- Load configuration sections using options type names without their trailing `Options` suffix, including generated feature options and the shared `Audit`, `Mediation`, and `WriteStore` settings.
- Format generated registrars and feature build extensions with consistent spacing between registration stages and wrapped options defaults.
- Create scoped Web API HTTP clients through `IHttpClientFactory`, using the fully qualified feature service interface as the client name; preserve host-configured headers and handlers, apply feature transport settings, and dispose clients with their scope while pooling handlers.
- Generate Web API feature services and clients alongside gRPC, with JSON POST routes derived from model, scope, area, unit, and feature names; configure hosted listeners and remote HTTP clients through feature options, preserve request tracing and validation failures, and compose either transport through feature and host build extensions.
- Register generated transitional services with their `Revision` result contract and preserve aggregate identity and revision references during JSON deserialization.
- Generate protobuf binders and an exported assembly `Binder : IBinder` for shared model projects outside Unit, Feature, and Host conventions; compose referenced assembly binders once per runtime model before features in hosts and standalone feature executables, preserving custom contracts and binder overrides.
- Generate and register protobuf binders for feature result/view records and recursively referenced local output DTOs, including collection elements, nested types, and empty results, while preserving custom binders and partial-declaration guards.
- Support extra project namespace nodes in the model scope, identify units and features by their same-name record's aggregate/causal base or role attribute, and preserve `.Host` project composition without a host class, record, or attribute. Generated feature projects include `OutputType=Exe`; handwritten feature executables set it explicitly because project name length no longer selects their output type. Host projects retain the executable default.
- Generate executable feature and `.Host` programs with one-call builder composition, host extensions named after the namespace node before `Host`, referenced feature discovery, independent entry-point/build overrides, once-per-container registrars, and replaceable in-memory persistence and shared-service defaults.
- Restore causal metadata and transitional targets during protobuf deserialization while keeping their public API immutable; reserve the computed model's old field number and preserve existing request payload tags.
- Generate `Build{Feature.Name}` application extensions that use the container associated by `BuildMu`, invoke feature registrars, and map hosted gRPC services; defer container verification and configured listener setup until startup to support fluent feature composition.
- Validate container receivers and provide resource-backed guard messages for container composition extensions and generated feature mode and IPC registrations.
- Generate feature container extensions for hosted and remote modes, move hosted domain registrations into `RegisterMode`, and apply gRPC host/client settings with scoped services, consumer-specific mediator fallbacks, and container-owned client channels.
- Add hosted and remote gRPC feature configuration for the listening port or service address, client timeout, detailed errors, and nullable message-size limits.
- Register the configured write store through generated unit registrars using each unit's aggregate and identity types and a globally qualified static call to avoid target-project name ambiguity.
- Conditionally register a scoped GUID allocator for each generated creational service when no custom allocator exists in the domain or feature assembly.
- Generate partial feature options records derived from `Mu.Configuration.Options`, preserving existing derivations and requiring partial declarations before extending existing options.
- Register default auditors, mediators, scope managers, and scribes conditionally so earlier matching conditional registrations take precedence.
- Include the namespace in generated source hint names to avoid collisions between types with the same name in different namespaces.
- Add `MediationOptions` and `RegisterMediator` container extensions accepting options or configuration and registering a scoped in-memory mediator by default.
- Add `RegisterAuditor` container extensions accepting audit options or configuration and registering a singleton in-memory auditor by default.
- Add `InMemoryAuditor` with thread-safe message capture, outcome and failure recording, and immutable audit entry snapshots for development and testing.
- Register a scoped custom root for mutational features when a matching implementation exists, falling back to the default root through generated feature registrars.
- Register scoped invariant and transform collections through generated feature registrars, including generated default transforms and custom registrars on nested and child-namespace implementations.
- Apply aggregate and component protobuf binders through generated unit registrars and request and payload binders through generated feature registrars, assuming each model is bound exactly once and supporting custom binders on non-partial models.
- Register the application service provider, scoped in-memory mediator, singleton scribe and scope manager, and logging through `AddMu()`, including hosts created with `BuildMu()`.
- Populate visitor metadata from source symbols so missing component binders, equality/comparison members, and feature service/gRPC artifacts are generated while existing implementations are preserved. Generated services use the mediator and runtime result contracts; gRPC clients accept a timeout directly.
- Register all implemented model visitors, including component, feature, and feature-reference binders and service/gRPC generators, with distinct generated source names.
- Generate gRPC clients with trace headers, deadlines, and cancellation forwarding; add request guards to generated services and nest gRPC implementations under Service.Grpc.
- Replace ThrowIf checks with Ardalis guards and resource-backed messages, including generated identifier conversions and cancellation checks that preserve the original token.
- Migrate Mu runtime extension methods to C# 14 extension blocks while preserving behavior and keeping Muify and Mu.Modelling compatible with C# 7.3.
- Move remaining guard and precondition messages into class-level resource files while preserving exception types, parameter names, and message text.
- Initial Release
- Add `IScribe` and `Scribe` to manage ambient ledger causation and correlation through disposable use case scopes, restoring parent context and supporting initialization from an incoming ledger with localized Ardalis guards.
- Generate unit protobuf binders and identity allocator registrars through the model generation pipeline.
- Discover referenced domain units and generate feature facts with their declared payloads, namespaces, and internal constructors.
- Build generated feature facts with the shared syntax engine, including imports, constructors, properties, and conversion operators.
- Populate aggregate properties so generated transforms apply matching fact payloads.
- Generate creational, transitional, and query base records for partial features without an existing use-case base.
- Generate JSON constructors for partial features without explicit constructors, restoring their payload, causal identity, proposed time, and transitional target.
- Generate public parameterless constructors alongside feature JSON constructors, preserving payload initializers and initializing causal metadata through the feature base.
- Implement feature service contract and service visitors with the shared syntax builder, including asynchronous handler delegation within audit and tracing scopes.
- Implement nested gRPC service contracts and services with the shared syntax builder, including operation metadata, call cancellation, and incoming trace ledger scopes.
- Add error MUIFY05 when a positional record deriving from Aggregate or annotated with Unit<> does not satisfy the new() constraint.
- Extend MUIFY05 to positional Creational, Transitional, and Query features, including features identified by their attributes before base generation.