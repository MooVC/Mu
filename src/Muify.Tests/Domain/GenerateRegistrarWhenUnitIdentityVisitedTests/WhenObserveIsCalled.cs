namespace Muify.Domain.GenerateRegistrarWhenUnitIdentityVisitedTests;

using MooVC.Syntax;
using MooVC.Syntax.CSharp;
using Mu.Modelling;
using Mu.Modelling.Testing;
using Muify;

public sealed class WhenObserveIsCalled
{
    private const string DescendantFeatureAllocatorNamespace = "MooVC.Testing.Mechanics.Car.Register.Allocation";
    private const string FeatureAllocatorNamespace = "MooVC.Testing.Mechanics.Car.Register";

    [Test]
    public async Task GivenAPartialUnitWhenHasRegistrarIsFalseThenRegistrarDefinitionIsGenerated()
    {
        // Arrange
        const string expected = """
            namespace MooVC.Testing.Mechanics.Car;

            using System;
            using SimpleInjector;

            partial class Allocator
                : global::Mu.Composition.IRegistrar
            {
                public static void Register(global::Microsoft.Extensions.Configuration.IConfiguration configuration, global::SimpleInjector.Container container)
                {
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(configuration, message: "The source for configuration values must be provided.");
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(container, message: "The container must be provided.");

                    container.RegisterConditional<global::Mu.Modelling.Services.IAllocator<global::MooVC.Testing.Mechanics.Car.Registration>, global::MooVC.Testing.Mechanics.Car.Allocator>(
                        global::SimpleInjector.Lifestyle.Scoped,
                        context => context.Consumer.ImplementationType.Namespace.StartsWith("MooVC.Testing.Mechanics.Car", StringComparison.Ordinal));
                }
            }
            """;

        var visitor = new GenerateRegistrarWhenUnitIdentityVisited();
        Model model = TestData.Single.Model;

        Unit car = TestData.Single.Car._Value
            .WithMetadata(metadata => metadata
                .WithAllocator(allocator => allocator
                    .HasRegistrar(false)
                    .IsPartial(true)
                    .WithDefinition((Name: "Allocator", Qualifier: "MooVC.Testing.Mechanics.Car"))));

        Model.Graph.Areas.Area.Units.Unit unit = new(TestData.Single.Units, 0, model, car);
        Model.Graph.Areas.Area.Units.Unit.Identity identity = new(unit, model, unit._Value.Identity);

        // Act
        IEnumerable<File> result = visitor.Observe(identity);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
        _ = await Assert.That(definition.Hint).IsEqualTo("MooVC.Testing.Mechanics.Car.Allocator.Registrar");
    }

    [Test]
    public async Task GivenAPartialUnitWhenHasRegistrarThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateRegistrarWhenUnitIdentityVisited();
        Model model = TestData.Single.Model;

        Unit car = TestData.Single.Car._Value.WithMetadata(metadata => metadata.WithAllocator(allocator => allocator
            .IsPartial(true)
            .HasRegistrar(true)));

        Model.Graph.Areas.Area.Units.Unit unit = new(TestData.Single.Units, 0, model, car);
        Model.Graph.Areas.Area.Units.Unit.Identity identity = new(unit, model, unit._Value.Identity);

        // Act
        IEnumerable<File> result = visitor.Observe(identity);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GivenAUnitWhenHasRegistrarIsFalseThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateRegistrarWhenUnitIdentityVisited();
        Model model = TestData.Single.Model;

        Unit car = TestData.Single.Car._Value.WithMetadata(metadata => metadata.WithAllocator(allocator => allocator
            .IsPartial(false)
            .HasRegistrar(false)));

        Model.Graph.Areas.Area.Units.Unit unit = new(TestData.Single.Units, 0, model, car);
        Model.Graph.Areas.Area.Units.Unit.Identity identity = new(unit, model, unit._Value.Identity);

        // Act
        IEnumerable<File> result = visitor.Observe(identity);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    [Test]
    [Arguments(DescendantFeatureAllocatorNamespace)]
    [Arguments(FeatureAllocatorNamespace)]
    public async Task GivenAPartialAllocatorWhenDefinedInAFeatureNamespaceThenNothingIsGenerated(string allocatorNamespace)
    {
        // Arrange
        const string allocatorName = "FeatureAllocator";
        var visitor = new GenerateRegistrarWhenUnitIdentityVisited();
        Model model = TestData.Single.Model;

        Unit car = TestData.Single.Car._Value.WithMetadata(metadata => metadata.WithAllocator(allocator => allocator
            .HasRegistrar(false)
            .IsPartial(true)
            .WithDefinition((Name: allocatorName, Qualifier: allocatorNamespace))));

        Model.Graph.Areas.Area.Units.Unit unit = new(TestData.Single.Units, 0, model, car);
        Model.Graph.Areas.Area.Units.Unit.Identity identity = new(unit, model, unit._Value.Identity);

        // Act
        IEnumerable<File> result = visitor.Observe(identity);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GivenAUnitWhenAllocatorIsUndefinedThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateRegistrarWhenUnitIdentityVisited();
        Model model = TestData.Single.Model;
        Model.Graph.Areas.Area.Units.Unit unit = new(TestData.Single.Units, 0, model, TestData.Single.Car._Value);
        Model.Graph.Areas.Area.Units.Unit.Identity identity = new(unit, model, unit._Value.Identity);

        // Act
        IEnumerable<File> result = visitor.Observe(identity);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }
}