namespace Mu.Communications.PubSub.Composition.ContainerExtensionsTests;

using Light.GuardClauses.Exceptions;
using MooVC;
using Mu.Modelling.Behavior;
using Mu.Persistence.Composition;
using Mu.Testing;
using SimpleInjector;
using SimpleInjector.Lifestyles;
using PolicyResources = Mu.Communications.PubSub.Composition.ContainerExtensions_Resources;

public sealed class WhenRegisterPolicyIsCalled
{
    private const string Name = "test-policy";

    [Test]
    public async Task GivenNullContainerThenIdentifiesTheArgument()
    {
        // Arrange
        Container container = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, TestData.TestPolicy>());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(container));
        _ = await Assert.That(error.Message).StartsWith(PolicyResources.RegisterPolicyContainerRequired);
    }

    [Test]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments(" ", typeof(WhiteSpaceStringException))]
    public async Task GivenBlankNameThenIdentifiesTheArgument(string name, Type expected)
    {
        // Arrange
        using var container = new Container();

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, TestData.TestPolicy>(name));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(name));
        _ = await Assert.That(error.Message).StartsWith(PolicyResources.RegisterPolicyNameRequired);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenGeneratedAndNamedRegistrationThenUsesTheExplicitNameOnce(bool generatedFirst)
    {
        // Arrange
        using var container = new Container();

        if (generatedFirst)
        {
            _ = container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, TestData.TestPolicy>();
        }

        // Act
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, TestData.TestPolicy>(Name);
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, TestData.TestPolicy>(Name);
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, TestData.TestPolicy>();
        Subscription subscription = container.GetInstance<IDispatcher>().Subscriptions.Single();

        // Assert
        _ = await Assert.That(subscription.Name).IsEqualTo(Name);
        _ = await Assert.That(subscription.Fact).IsEqualTo(typeof(TestData.TestFact));
        _ = await Assert.That(subscription.MaxAttempts).IsEqualTo(3);
        _ = await Assert.That(subscription.RetryDelay).IsEqualTo(TimeSpan.FromSeconds(1));
    }

    [Test]
    public async Task GivenConflictingNamesForOnePolicyThenReportsTheConflict()
    {
        // Arrange
        using var container = new Container();
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, TestData.TestPolicy>(Name);

        // Act
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() =>
            container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, TestData.TestPolicy>("new-name"));

        // Assert
        _ = await Assert.That(error.Message).IsEqualTo(Dispatcher_Resources.RegisterConflictingName.Format(typeof(TestData.TestPolicy), typeof(TestData.TestFact)));
    }

    [Test]
    public async Task GivenNoPoliciesThenPublishingRequiresNoConsumerOrDeliveryLoop()
    {
        // Arrange
        using var container = new Container();
        container.Options.DefaultScopedLifestyle = new AsyncScopedLifestyle();
        _ = container.RegisterWriteStore<TestData.TestAggregate, Guid>();
        IDispatcher dispatcher = container.GetInstance<IDispatcher>();

        // Act
        int attempts = await dispatcher.Dispatch(CancellationToken.None);

        // Assert
        _ = await Assert.That(dispatcher.Subscriptions).IsEmpty();
        _ = await Assert.That(attempts).IsEqualTo(0);
    }

    [Test]
    public async Task GivenAbstractFactThenRejectsAnIncompatibleTypedPolicy()
    {
        // Arrange
        using var container = new Container();

        // Act
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() =>
            container.RegisterPolicy<TestData.TestAggregate, Guid, Fact<TestData.TestAggregate>, IPolicy<Fact<TestData.TestAggregate>, Guid>>());

        // Assert
        _ = await Assert.That(error.Message).IsEqualTo(PolicyResources.RegisterPolicyConcreteFactRequired);
    }

    [Test]
    public async Task GivenNullContainerForAnAggregatePolicyThenIdentifiesTheArgument()
    {
        // Arrange
        Container container = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            container.RegisterPolicy<TestData.TestAggregate, Guid, IPolicy>());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(container));
        _ = await Assert.That(error.Message).StartsWith(PolicyResources.RegisterPolicyContainerRequired);
    }

    [Test]
    [Arguments("", typeof(EmptyStringException))]
    [Arguments(" ", typeof(WhiteSpaceStringException))]
    public async Task GivenBlankNameForAnAggregatePolicyThenIdentifiesTheArgument(string name, Type expected)
    {
        // Arrange
        using var container = new Container();

        // Act
        ArgumentException error = Assert.Throws<ArgumentException>(() => container.RegisterPolicy<TestData.TestAggregate, Guid, IPolicy>(name));

        // Assert
        _ = await Assert.That(error.GetType()).IsEqualTo(expected);
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(name));
        _ = await Assert.That(error.Message).StartsWith(PolicyResources.RegisterPolicyNameRequired);
    }

    [Test]
    public async Task GivenTwoConsumersWithOneNameThenRejectsSharedReceipts()
    {
        // Arrange
        using var container = new Container();
        container.RegisterInstance(Substitute.For<IPolicy<TestData.TestFact, Guid>>());
        const string name = Name;
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, IPolicy<TestData.TestFact, Guid>>(name);
        _ = container.RegisterPolicy<TestData.TestAggregate, Guid, TestData.TestFact, TestData.TestPolicy>(name);
        IDispatcher dispatcher = container.GetInstance<IDispatcher>();

        // Act
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => _ = dispatcher.Subscriptions);

        // Assert
        _ = await Assert.That(error.Message).IsEqualTo(Dispatcher_Resources.CreateRoutesDuplicateName.Format(name, typeof(TestData.TestFact)));
    }
}