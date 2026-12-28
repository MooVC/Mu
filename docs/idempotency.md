# Transactional request idempotency

If a caller loses the response to a mutation, it can resend the same request. Mu records a **receipt** containing the request fingerprint and the original result. A successful mutation commits the receipt and its facts in one transaction. This applies to creations and transitions dispatched through the hosted handler pipeline, including generated Web API and gRPC endpoints. Queries always execute.

## Retry the same request

Create the request once, outside the retry loop. Persist the original request if retries must survive a client restart. Keep its nonempty `Identity`, `Proposed` timestamp, target and input fields intact. A new request object constructed from the business fields alone normally gets a new identity.

```csharp
var request = new Open { Owner = new Owner("Ada") };
Result<Guid> opened = await mediator.Execute<Open, Guid>(request, cancellationToken);

// The same request can be sent again after a timeout.
Result<Guid> replay = await mediator.Execute<Open, Guid>(request, cancellationToken);
```

| What happened on the first attempt | What a retry does |
| --- | --- |
| The operation committed | Returns the original value, even if the aggregate has changed since then. |
| Domain validation failed | Returns the original validation messages and member names. No proposed facts are retained. |
| The operation is still running | Waits for that key. After a rollback, one waiter can execute the mutation. Canceling a waiter leaves the owner running. |
| An exception or cancellation interrupted the operation before commit | Can execute again. No provisional facts or receipt survived the rollback. |
| The client lost contact during commit | Checks for the receipt. A committed result is replayed, otherwise the operation can run again. |
| The receipt expired | Treats the request as a new execution. Normal optimistic concurrency checks apply. |

Mu reconstructs the outcome with the current attempt's tracing ledger. A retry of a transition returns the original revision, including its timestamp. A distinct request targeting a stale revision can still raise `StreamConcurrencyException`.

## Keys and conflicts

Within a store, the key combines the caller scope, operation name and `UseCase.Identity`. The operation defaults to the full request type name. Marten also separates event schemas and aggregate categories. Keep those names stable while callers may retry. The request fingerprint uses SHA-256 over JSON with object properties sorted by ordinal name. It includes public fields, proposal time, target identity, expected revision and application data. Array order matters. Mu excludes the root `Identity` and `Model` properties and the surrounding trace metadata.

Changing the input under a committed key raises `IdempotencyConflictException` before the handler runs. To correct a rejected request, construct a new request. Web API returns HTTP 409 and gRPC returns `AlreadyExists`. Mu attaches the original identity in the `mu-idempotency-conflict` response header or trailer. Generated clients recognize a matching conflict and raise the same exception as a local call.

## Caller scope and retention

Mu uses the authenticated identity's scheme, subject issuer, tenant and subject. It recognizes `NameIdentifier` or `sub`, and `tid`, `tenant_id` or the mapped Microsoft tenant ID claim. Anonymous and local calls without an authenticated principal share an empty scope. Multiple authenticated identities or an authenticated identity without a subject require an explicit resolver.

**Authorize every attempt before replay.** Enforce access at the endpoint or in `ResolveScope`. A replay skips the inner mutation handler, including any checks there. For multitenant hosts with custom identity conventions, derive the scope from trusted authenticated context. Use an unambiguous representation of tenant and caller, and apply the same policy on all hosts.

Register options once in the Simple Injector container returned by `builder.AddMu()`. This example gives the account operation a stable name and keeps completed results for seven days.

```csharp
using Mu.Persistence.Configuration;

container.RegisterInstance(new IdempotencyOptions
{
    Operation = request => request is Open ? "accounts.open" : request.GetType().FullName!,
    Retention = TimeSpan.FromDays(7),
});
```

An optional `ResolveScope` delegate receives the mutation and cancellation token and returns a `ValueTask<string>`. It runs before each lookup and can reject a request. Each operation name must uniquely identify a compatible request and result within a scope.

Retention defaults to no expiry. A positive duration runs from completion and replays do not extend it. Choose a window longer than the longest expected retry interval. In-memory streams discard expired receipts on subsequent requests. Marten replaces an expired receipt when its key is reused. Plan separate cleanup of expired rows if you need physical deletion.

## Storage and deployment

- **In memory**. Receipts and committed facts live in the same stream instance. Only callers sharing that instance coordinate with one another. Restarting the process loses both.
- **Marten**. All hosts must use the same PostgreSQL database, document schema, event schema and category. A transaction-scoped advisory lock coordinates each key. The receipt is a Marten document in `mt_doc_mu_idempotency`. For deployments using migrations, include both mappings when generating the schema and apply it before starting the host.

```csharp
options.Events.StreamIdentity = JasperFx.Events.StreamIdentity.AsString;
_ = options.Events.AddEventType<Mu.Infrastructure.Persistence.Marten.Fact>();
_ = options.Schema.For<Mu.Infrastructure.Persistence.Marten.IdempotencyReceipt>();
```

The [Marten setup example](../README.md#postgresql-persistence-with-marten) shows the complete registration. Existing facts have no receipts for requests executed before this feature was enabled. Coordinate upgrades so that every host handling retries participates.

Keep the JSON shapes of requests and results compatible across deployments. Mu snapshots each result using System.Text.Json and checks that it can be read back before committing. A serialization error rolls back the transaction. Include all meaningful input and result data in the JSON contract. Receipt data can contain application values and validation messages.

## Transaction boundary

`RegisterWriteStore` and `RegisterStream` install the decorator for matching `IHandler<TUseCase, TResult>` registrations. `RegisterMarten` uses that same path. Direct calls to a domain service or `IWriteStore.Save` bypass the decorator. The signature of `Save` is unchanged.

A custom stream can implement `IIdempotencyStore`. A custom write store can implement that interface itself or supply its coordinator through `IWriteStore.Idempotency`. The coordinator must own the same transaction used for the mutation's reads and saves. Stores without a coordinator continue executing each attempt.

Await all stream operations before returning from the handler. Use sequential operations on the same stream instance. A request cannot start another idempotent request on that stream. A [policy delivery](event-delivery.md) can issue sequential requests on its own stream. Their writes and receipts commit with the policy. Operations through other streams, HTTP requests, emails and external message delivery fall outside the transaction.