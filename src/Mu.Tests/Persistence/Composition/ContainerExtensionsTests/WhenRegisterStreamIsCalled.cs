namespace Mu.Persistence.Composition.ContainerExtensionsTests;

using System.Collections.Immutable;
using Microsoft.Extensions.Configuration;
using Mu.Communications.Messaging;
using Mu.Modelling.Services;
using Mu.Modelling.State;
using Mu.Testing;
using SimpleInjector;
using SimpleInjector.Lifestyles;

public sealed class WhenRegisterStreamIsCalled
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenExplicitStreamThenGeneratedDefaultsCannotOverrideIt(bool defaultsFirst)
    {
        using var container = new Container();
        container.Options.DefaultScopedLifestyle = new AsyncScopedLifestyle();
        container.RegisterInstance<IServiceProvider>(container);
        container.RegisterInstance(Substitute.For<ITransform<TestData.TestAggregate>>());
        IStream<Guid> stream = Substitute.For<IStream<Guid>>();
        _ = stream.Find(Arg.Any<IStream<Guid>.FindOptions>(), CancellationToken.None).Returns(ImmutableArray<Event>.Empty);

        if (defaultsFirst)
        {
            _ = container.RegisterWriteStore<TestData.TestAggregate, Guid>();
        }

        _ = container.RegisterStream<TestData.TestAggregate, Guid>(stream);

        if (!defaultsFirst)
        {
            _ = container.RegisterWriteStore<TestData.TestAggregate, Guid>();
        }

        IWriteStore<TestData.TestAggregate, Guid> store = container.GetInstance<IWriteStore<TestData.TestAggregate, Guid>>();
        _ = await store.Get(TestData.Identity, 1, CancellationToken.None);

        _ = await stream.Received(1).Find(Arg.Is<IStream<Guid>.FindOptions>(options => options.Identity == TestData.Identity), CancellationToken.None);
    }

    [Test]
    public async Task GivenNullContainerThenThrowsArgumentNullException()
    {
        // Arrange
        Container container = default!;
        IStream<Guid> stream = Substitute.For<IStream<Guid>>();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => container.RegisterStream<TestData.TestAggregate, Guid>(stream));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(container));
    }

    [Test]
    public async Task GivenNullStreamThenThrowsArgumentNullException()
    {
        // Arrange
        using var container = new Container();
        IStream<Guid> stream = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => container.RegisterStream<TestData.TestAggregate, Guid>(stream));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(stream));
    }

    [Test]
    public void GivenUnregisteredExternalProviderThenResolutionFailsEvenWhenAnotherAggregateUsesMemory()
    {
        var settings = new Dictionary<string, string?> { ["WriteStore:Type"] = "External" };
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        using var container = new Container();
        container.Options.DefaultScopedLifestyle = new AsyncScopedLifestyle();
        container.RegisterInstance<IServiceProvider>(container);

        _ = container.RegisterWriteStore<OtherAggregate, Guid>();
        _ = container.RegisterWriteStore<TestData.TestAggregate, Guid>(configuration);

        _ = Assert.Throws<ActivationException>(() => container.GetInstance<IWriteStore<TestData.TestAggregate, Guid>>());
    }

    public sealed record OtherAggregate : Aggregate;
}