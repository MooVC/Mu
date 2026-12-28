namespace Mu.Persistence.Composition.ContainerExtensionsTests;

using Mu.Communications.Mediation;
using Mu.Communications.Messaging;
using Mu.Modelling.Behavior;
using Mu.Persistence.Configuration;
using Mu.Testing;
using SimpleInjector;
using SimpleInjector.Lifestyles;
using DependencyScope = SimpleInjector.Scope;

public sealed partial class WhenRegisterWriteStoreIsCalled
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenRepeatedRegistrationsThenDecoratesTheMatchingMutationOnceAcrossScopes(bool explicitStream)
    {
        // Arrange
        using Container container = CreateContainer();
        var request = new TestData.TestCreational(TestData.Identity, TestData.ProposedAt);
        var handler = new CountingHandler<TestData.TestCreational>();
        container.RegisterInstance<IHandler<TestData.TestCreational, int>>(handler);
        _ = container.RegisterWriteStore<WhenRegisterStreamIsCalled.OtherAggregate, Guid>();
        _ = container.RegisterWriteStore<TestData.TestAggregate, Guid>();

        if (explicitStream)
        {
            _ = container.RegisterStream<TestData.TestAggregate, Guid>(new InMemoryStream<Guid>());
        }

        _ = container.RegisterWriteStore<TestData.TestAggregate, Guid>();

        // Act
        int first = await RunInScope(container, request);
        int repeated = await RunInScope(container, request with { });

        // Assert
        _ = await Assert.That(repeated).IsEqualTo(first);
        _ = await Assert.That(handler.Executions).IsEqualTo(1);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenExternalStoreThenUsesItsCoordinatorAndExplicitOptions(bool registerAfterDefaults)
    {
        // Arrange
        const string operation = "rename";
        const string caller = "tenant";
        using Container container = CreateContainer();
        var request = new TestData.TestTransitional(TestData.Identity, TestData.ProposedAt, TestData.CreateReference());
        var handler = new CountingHandler<TestData.TestTransitional>();
        var store = new ExternalStore();
        var provider = new WriteStoreOptions { Type = new WriteStoreType("External") };

        var options = new IdempotencyOptions
        {
            Operation = _ => operation,
            ResolveScope = (_, _) => ValueTask.FromResult(caller),
            Retention = TimeSpan.FromHours(1),
        };

        if (!registerAfterDefaults)
        {
            container.RegisterInstance<IWriteStore<TestData.TestAggregate, Guid>>(store);
            container.RegisterInstance(options);
        }

        _ = container.RegisterWriteStore<TestData.TestAggregate, Guid>(provider);
        container.RegisterInstance<IHandler<TestData.TestTransitional, int>>(handler);

        if (registerAfterDefaults)
        {
            container.RegisterInstance<IWriteStore<TestData.TestAggregate, Guid>>(store);
            container.RegisterInstance(options);
        }

        var expected = new IdempotencyRequest(request.Identity, operation, caller, RequestFingerprint.Create(request), options.Retention);

        // Act
        int first = await RunInScope(container, request);
        int repeated = await RunInScope(container, request with { });

        // Assert
        _ = await Assert.That(repeated).IsEqualTo(first);
        _ = await Assert.That(handler.Executions).IsEqualTo(1);
        _ = await Assert.That(store.Requests.Count).IsEqualTo(2);
        _ = await Assert.That(store.Requests[0].Key).IsEqualTo(expected.Key);
        _ = await Assert.That(store.Requests[0].Fingerprint).IsEqualTo(expected.Fingerprint);
        _ = await Assert.That(store.Requests[0].Retention).IsEqualTo(options.Retention);
        _ = await Assert.That(container.GetRegistration<IStream<Guid>>()).IsNull();
    }

    [Test]
    public async Task GivenQueryThenInvokesTheHandlerOnEveryAttemptWithoutResolvingAnIdempotencyScope()
    {
        // Arrange
        using Container container = CreateContainer();
        var query = new TestQuery(TestData.Identity, TestData.ProposedAt);
        var handler = new CountingHandler<TestQuery>();
        _ = container.RegisterWriteStore<TestData.TestAggregate, Guid>();
        container.RegisterInstance(new IdempotencyOptions { ResolveScope = (_, _) => throw new InvalidOperationException() });
        container.RegisterInstance<IHandler<TestQuery, int>>(handler);

        // Act
        int first = await RunInScope(container, query);
        int repeated = await RunInScope(container, query);

        // Assert
        _ = await Assert.That(repeated).IsNotEqualTo(first);
        _ = await Assert.That(handler.Executions).IsEqualTo(2);
    }

    private static async Task<int> RunInScope<TUseCase>(Container container, TUseCase request)
        where TUseCase : UseCase
    {
        using DependencyScope scope = AsyncScopedLifestyle.BeginScope(container);
        IHandler<TUseCase, int> handler = container.GetInstance<IHandler<TUseCase, int>>();
        var intent = new Intent<TUseCase>(TestData.CreateLedger(), request);
        Outcome<int> outcome = await handler.Handle(intent, CancellationToken.None);

        return outcome.Result.Value;
    }
}