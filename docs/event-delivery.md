# Reliable event publication and policy execution

The in-memory and Marten providers publish **every committed fact** as a typed event. The stream transaction writes the event batch once. That log supplies both aggregate history and independent subscriptions, so there is no gap between committing a fact and publishing its event. This works for direct stream writes, handwritten stores built on those streams, generated mutations and changes made inside a policy. No subscriber needs to be present at commit time.

A [replayed request](idempotency.md), an unchanged save, failed validation or a rolled-back write publishes nothing new. A batch of three facts produces three events with consecutive origin revisions and the same commit timestamp. Each policy gets an independent subscription. If an audit policy succeeds and a welcome email fails, only the email policy retries.

## Add a policy to a generated feature

Implement `IPolicy<Opened, Guid>` in the Open feature's assembly and namespace or a child namespace. Muify discovers concrete, accessible implementations, including nested types and policies whose fact is generated in the same compilation. Register the application service used by your policy in the Mu container.

```csharp
using Mu.Communications.Messaging;
using Mu.Communications.PubSub;

public sealed class WelcomeOwner(IWelcomeMessages messages) : IPolicy<Opened, Guid>
{
    public Task Apply(Event<Opened, Guid> @event, CancellationToken cancellationToken)
    {
        return messages.Send(
            account: @event.Origin.Identity,
            idempotencyKey: @event.Fact.Identity,
            cancellationToken: cancellationToken);
    }
}
```

Here `IWelcomeMessages` is an application service that deduplicates sends by the supplied key. Mu preserves the committed fact, its identity, proposal time, origin revision and commit timestamp. Each attempt gets a new dependency scope. The host enters the internal audit scope and uses the event ledger for follow-up commands.

Hosted mutations register each discovered typed policy separately. Queries and remote clients add no subscriptions. If you replace the generated mode registration, register those policies yourself. The persistence provider still publishes every fact. Hosts with no policies run no subscriber loops.

## Configure the host

```csharp
using Mu.Communications.PubSub;
using Mu.Communications.PubSub.Composition;
using Mu.Communications.PubSub.Configuration;
using Mu.Composition;

var builder = WebApplication.CreateBuilder(args);
var container = builder.AddMu();
container.RegisterInstance<IWelcomeMessages>(messages);
container.RegisterInstance(new DeliveryOptions
{
    MaxAttempts = 3,
    RetryDelay = TimeSpan.FromSeconds(1),
    PollInterval = TimeSpan.FromMilliseconds(250),
});

// Give this policy a stable name that survives CLR type and namespace changes.
container.RegisterPolicy<Account, Guid, Opened, WelcomeOwner>("accounts.welcome");

await using var app = builder.BuildOpen();
await app.RunAsync();
```

The example shows the defaults. Repeating the generated registration is safe. An explicit name takes precedence over the generated default, which is the policy's full type name. Each subscription name must be unique for its fact filter.

**Plan for replay before deployment.** A new subscription starts at the beginning of retained history, including events written before it was registered. Changing a subscription name creates a new subscription. To preserve progress during a rename, pass the previous name explicitly. Keep Marten event aliases, category and schemas stable across deployments.

## Subscribe to all events of an aggregate

For a transport or an audit log, implement the untyped `IPolicy` and register it once for the aggregate. This includes facts that have no corresponding generated feature. A typed policy and an aggregate-wide policy have separate progress, retries and dead letters.

```csharp
public sealed class ForwardAccountEvents(IPublisher transport) : IPolicy
{
    public Task Apply(Event @event, CancellationToken cancellationToken)
    {
        return transport.Publish(cancellationToken, @event);
    }
}
```

Register the transport and the forwarding policy before building the host. Here `broker` is an application-supplied adapter that waits for durable acceptance from a message broker.

```csharp
container.RegisterInstance<IPublisher>(broker);
container.RegisterPolicy<Account, Guid, ForwardAccountEvents>("accounts.broker");
```

The built-in streams own their transaction-bound `IPublisher` implementations. Registering a transport in the application container only makes it available to your policies. The forwarding policy controls which events leave the application. For an individual event type, implement a typed policy such as `IPolicy<Opened, Guid>` instead.

To read the log directly, create a `Subscription` with `typeof(Fact<Account>)` for all account events or `typeof(Opened)` for that exact fact. Call `store.Delivery!.Deliver(subscription, handle, cancellationToken)` once per attempt. A later process can resume with the same subscription name and filter on the same Marten database. Use a distinct name when you need an independent copy.

## What commits together

- **Policy work in the same stream**. Mu commits sequential writes and nested idempotent request receipts on that stream instance with the policy's completion receipt. If the policy throws, those changes roll back. Returning normally acknowledges the event. If a failed command result should trigger a retry, inspect it and throw. Await all work before returning.
- **Other streams and external systems**. A process can stop after an external side effect succeeds and before its receipt commits. Delivery is at least once. Await durable acceptance in `IPublisher.Publish` and propagate failures. Use a stable deduplication key per effect, for example the consumer name and fact identity, or the category, aggregate ID and revision. A channel write alone only confirms acceptance by that in-process channel.
- **Manual calls**. Calling a policy or publisher directly bypasses delivery receipts. The existing channel-based `InMemoryPolicyApplicator` remains a separate subscriber path. Avoid wiring the same effect through both paths.

## Failures and recovery

The host starts one `ISubscriber` per registered policy and filter. Each subscriber polls independently. It selects the earliest visible pending position for each subscription. A delayed retry holds later events in that subscription until it succeeds or exhausts its attempts. There is no global ordering across consumers. A PostgreSQL transaction may commit a lower sequence late. Its event remains eligible even if a higher sequence has already completed.

The first delivery counts toward `MaxAttempts`. A callback timeout consumes an attempt. Canceling delivery on shutdown leaves the event pending. A storage outage while polling triggers a logged error and another poll. Once the attempt limit is reached, Mu records a dead letter and moves on. The recorded error is the exception type. It excludes the message and event payload.

Inspect failures from a trusted management operation. Use the affected aggregate's store and the original subscription. This example retries one selected position after correcting the cause.

```csharp
using Mu.Persistence;
using SimpleInjector.Lifestyles;

await using var scope = AsyncScopedLifestyle.BeginScope(container);
var dispatcher = container.GetInstance<IDispatcher>();
var subscription = dispatcher.Subscriptions.Single(item =>
    item.Fact == typeof(Opened) && item.Name == "accounts.welcome");
var delivery = container.GetInstance<IWriteStore<Account, Guid>>().Delivery!;
var failures = await delivery.GetDeadLetters(subscription, cancellationToken);

if (failures.Any(item => item.Position == selectedPosition))
{
    bool queued = await delivery.Retry(subscription, selectedPosition, cancellationToken);
}
```

`Retry` resets the selected failure's attempt count and returns false if that position is no longer dead-lettered. Later successes stay acknowledged. For deterministic testing before the host starts, `await dispatcher.Dispatch(cancellationToken)` attempts at most one event per active subscription. It returns the number of attempts, including failures. Zero can also mean the next retry is delayed or another worker is busy.

## Storage

**In memory**. The stream retains events, progress, pending retries and dead letters for its lifetime. Share the stream instance to share progress. Restarting the process loses this state.

**Marten**. Apply the [PostgreSQL mappings](../README.md#postgresql-persistence-with-marten) before enabling subscriptions when using explicit migrations. The `DeliveryReceipt` document uses the `mt_doc_mu_delivery` table. Workers coordinate through a transaction-scoped PostgreSQL advisory lock per subscription. Receipts track individual event positions to handle commits arriving out of order. Keep receipts for as long as their events can be read. Deleting a successful receipt makes that event eligible again. Large histories can increase polling cost. Measure the query against your history size and tune the poll interval accordingly.

**Custom stores**. Publish every event in the same transaction that persists its fact. `Event.FromFacts` creates the typed batch from the prior revision. Implement `IDeliveryStore` on your stream, or expose a coordinator through `IWriteStore.Delivery`. It must read only committed events, serialize competing attempts for a subscription, preserve retry state and commit local work with the receipt. An active subscriber on a store without this capability fails host startup. Existing stores used without subscriptions can continue to operate.