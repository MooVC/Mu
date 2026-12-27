# Evolving a Protobuf contract

Muify assigns field numbers from the current model. Adding a property can shift other fields, including the `Target` on a transition. Once clients depend on those numbers, save the original mapping before changing the type.

## Save the existing binder

Start with the model that shipped. In the project that declares the type, run the following command with Muify installed.

```sh
dotnet build -t:MuMaterializeBinder -p:MuBinder=Rename
```

The command creates `Rename.Binder.cs` next to the project file. It copies Muify's generated partial declaration, including the `IBinder` implementation. Review it and commit it with the type. The next build sees the implementation and skips generating that binder. Other types continue to use their existing conventions.

A short name selects a type in the project's root namespace. For other namespaces or nested types, supply the full name, such as `-p:MuBinder=Acme.Bank.Contracts.Account.Rename`. For projects targeting multiple frameworks, select one with `-f net10.0`. The command refuses to overwrite an existing file.

## Add a field

Suppose the original `Rename` request has `DisplayName` at tag 4 and `Target` at tag 5. Add an optional `Address` property to the request, then add just the last line below to the saved `Bind` method.

```csharp
meta.Add(1, "Identity");
meta.Add(2, "Proposed");
meta.Add(4, "DisplayName");
meta.Add(5, "Target");
meta.Add(6, nameof(Address));
```

Older clients omit `Address`, so the new server must accept a missing value. Older servers can ignore tag 6. Keep the existing tags and wire types, including any gaps. When renaming a property, update its name in the mapping and keep its number. Retire a removed field's number permanently.

You now maintain this mapping. Muify does not compare it with past releases. Test old clients against new servers and new clients against old servers. The [scaffold test](../scripts/README.md) exercises the command and verifies the resulting field numbers.

## Replay persisted facts

Marten stores fact payloads as JSON. Protobuf field numbers do not control replay. Keep the original fact alias resolvable and make sure older payloads still deserialize and reproduce the original state. The [PostgreSQL replay test](../src/Mu.Infrastructure.Persistence.Marten.Tests/Composition/ContainerExtensionsTests/WhenRegisterMartenIsCalled.Compatibility.cs) loads a 0.3.0 fact without the new optional field, appends a new fact, and reads both revisions.