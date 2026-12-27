namespace Mu.Composition.IHostApplicationBuilderExtensionsTests;

using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Mu.Auditing;
using Mu.Communications.Mediation;
using Mu.Communications.Mediation.Configuration;
using Mu.Communications.Messaging;
using Mu.Testing;
using SimpleInjector;
using SimpleInjector.Lifestyles;
using DependencyScope = SimpleInjector.Scope;

public sealed class WhenAddMuIsCalled
{
    [Test]
    public async Task GivenNullRootThenIdentifiesTheArgument()
    {
        // Arrange
        IHostApplicationBuilder root = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => root.AddMu());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(root));
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenApplicationHandlerWhenMediationOptionsAreConfiguredThenMediatorExecutesWithinScope(bool configureOptions)
    {
        // Arrange
        var subject = new HostApplicationBuilder();

        if (configureOptions)
        {
            var values = new Dictionary<string, string?>
            {
                [$"Mediation:{nameof(MediationOptions.Type)}"] = nameof(MediatorType.InMemory),
            };

            _ = subject.Configuration.AddInMemoryCollection(values);
        }

        IHandler<TestQuery, string> handler = Substitute.For<IHandler<TestQuery, string>>();
        var useCase = new TestQuery(TestData.Identity, TestData.ProposedAt);
        Result<string> expected = TestData.ResultValue;

        _ = handler
            .Handle(Arg.Any<Intent<TestQuery>>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(((Intent<TestQuery>)call[0]).Yields(expected)));

        // Act
        using Container container = subject.AddMu();
        container.Register<IHandler<TestQuery, string>>(() => handler, Lifestyle.Scoped);
        using IHost host = subject.Build();
        _ = host.Services.UseSimpleInjector(container);
        using DependencyScope scope = AsyncScopedLifestyle.BeginScope(container);
        IMediator mediator = container.GetInstance<IMediator>();
        IAuditor auditor = container.GetInstance<IAuditor>();
        Result<string> result = await mediator.Execute<TestQuery, string>(useCase, CancellationToken.None);

        // Assert
        _ = await Assert.That(mediator).IsTypeOf<InMemoryMediator>();
        _ = await Assert.That(auditor).IsTypeOf<InMemoryAuditor>();
        _ = await Assert.That(result).IsSameReferenceAs(expected);

        _ = await handler.Received(1).Handle(
            Arg.Is<Intent<TestQuery>>(intent => ReferenceEquals(intent.UseCase, useCase)),
            CancellationToken.None);
    }

    [Test]
    public async Task GivenCustomConfiguredMediatorTypeThenRegistersDefaultMediator()
    {
        // Arrange
        const string invalidType = "UnknownMediator";
        var subject = new HostApplicationBuilder();

        var values = new Dictionary<string, string?>
        {
            [$"Mediation:{nameof(MediationOptions.Type)}"] = invalidType,
        };

        _ = subject.Configuration.AddInMemoryCollection(values);

        // Act
        using Container container = subject.AddMu();
        container.RegisterInstance<IHandler<TestQuery, string>>(Substitute.For<IHandler<TestQuery, string>>());
        using IHost host = subject.Build();
        _ = host.Services.UseSimpleInjector(container);
        using DependencyScope scope = AsyncScopedLifestyle.BeginScope(container);
        IMediator mediator = container.GetInstance<IMediator>();

        // Assert
        _ = await Assert.That(mediator).IsTypeOf<InMemoryMediator>();
    }
}