namespace Muify.Domain.GenerateRegistrarWhenUnitVisitedTests;

using MooVC.Syntax.CSharp;
using Mu.Modelling;
using Mu.Modelling.Testing;
using Muify;
using Type = System.Type;

public sealed class WhenObserveIsCalled
{
    [Test]
    public async Task GivenAPartialUnitWhenHasRegistrarIsFalseThenRegistrarDefinitionIsGenerated()
    {
        // Arrange
        const string expected = """
            namespace MooVC.Testing.Mechanics.Car;

            using SimpleInjector;

            partial record Car
                : global::Mu.Composition.IRegistrar
            {
                public static void Register(global::Microsoft.Extensions.Configuration.IConfiguration configuration, global::SimpleInjector.Container container)
                {
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(configuration, message: "The source for configuration values must be provided.");
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(container, message: "The container must be provided.");

                    if (!global::Mu.Serialization.RuntimeTypeModelExtensions.HasBinding<global::MooVC.Testing.Mechanics.Car.Car>(global::ProtoBuf.Meta.RuntimeTypeModel.Default))
                    {
                        _ = global::Mu.Serialization.RuntimeTypeModelExtensions.BindOnce<global::MooVC.Testing.Mechanics.Car.Car>(global::ProtoBuf.Meta.RuntimeTypeModel.Default);
                    }

                    _ = global::Mu.Persistence.Composition.ContainerExtensions.RegisterWriteStore<global::MooVC.Testing.Mechanics.Car.Car, global::MooVC.Testing.Mechanics.Car.Registration>(
                        container,
                        configuration);
                }
            }
            """;

        var visitor = new GenerateRegistrarWhenUnitVisited();
        Model model = TestData.Single.Model;

        Unit car = TestData.Single.Units._Value[0].WithMetadata(metadata => metadata
            .IsPartial(true)
            .HasRegistrar(false));

        Model.Graph.Areas.Area.Units.Unit unit = new(TestData.Single.Units, 0, model, car);

        // Act
        IEnumerable<File> result = visitor.Observe(unit);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
        _ = await Assert.That(definition.Hint).IsEqualTo("MooVC.Testing.Mechanics.Car.Car.Registrar");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GivenOwnedComponentsWhenBindersAreGeneratedOrExistingThenTheyAreAppliedBeforeCustomRegistrars(bool hasBinder)
    {
        // Arrange
        const string expected = """
            namespace MooVC.Testing.Mechanics.Car;

            using SimpleInjector;

            partial record Car
                : global::Mu.Composition.IRegistrar
            {
                public static void Register(global::Microsoft.Extensions.Configuration.IConfiguration configuration, global::SimpleInjector.Container container)
                {
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(configuration, message: "The source for configuration values must be provided.");
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(container, message: "The container must be provided.");

                    if (!global::Mu.Serialization.RuntimeTypeModelExtensions.HasBinding<global::MooVC.Testing.Mechanics.Car.Wheel>(global::ProtoBuf.Meta.RuntimeTypeModel.Default))
                    {
                        _ = global::Mu.Serialization.RuntimeTypeModelExtensions.BindOnce<global::MooVC.Testing.Mechanics.Car.Wheel>(global::ProtoBuf.Meta.RuntimeTypeModel.Default);
                    }
                    if (!global::Mu.Serialization.RuntimeTypeModelExtensions.HasBinding<global::MooVC.Testing.Mechanics.Car.Car>(global::ProtoBuf.Meta.RuntimeTypeModel.Default))
                    {
                        _ = global::Mu.Serialization.RuntimeTypeModelExtensions.BindOnce<global::MooVC.Testing.Mechanics.Car.Car>(global::ProtoBuf.Meta.RuntimeTypeModel.Default);
                    }

                    _ = global::Mu.Persistence.Composition.ContainerExtensions.RegisterWriteStore<global::MooVC.Testing.Mechanics.Car.Car, global::MooVC.Testing.Mechanics.Car.Registration>(
                        container,
                        configuration);
                    _ = global::Mu.Composition.ContainerExtensions.RegisterOnce<global::MooVC.Testing.Mechanics.Car.Allocator>(container, configuration);
                }
            }
            """;

        var visitor = new GenerateRegistrarWhenUnitVisited();

        Component wheel = TestData.Single.Wheel._Value.WithMetadata(metadata => metadata
            .HasBinder(hasBinder)
            .WithCharacteristics(characteristics => characteristics.IsClass(true)));

        Unit car = TestData.Single.Car._Value
            .Owns(wheel)
            .WithMetadata(metadata => metadata
                .IsPartial(true)
                .HasRegistrar(false)
                .WithRegistrars((Name: "Allocator", Qualifier: TestData.Single.Car.Namespace)));

        Model.Graph.Areas.Area.Units.Unit unit = new(TestData.Single.Units, 0, TestData.Single.Model, car);

        // Act
        IEnumerable<File> result = visitor.Observe(unit);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
    }

    [Test]
    [Arguments(default, "global::System.Guid")]
    [Arguments(typeof(Guid), "global::System.Guid")]
    [Arguments(typeof(long), "long")]
    public async Task GivenAUnitWhenItsIdentityIsDefaultOrExplicitThenItsWriteStoreUsesTheCorrectTypes(Type? identity, string expectedIdentity)
    {
        // Arrange
        string expected = $$"""
            namespace MooVC.Testing.Mechanics.Car;

            using SimpleInjector;

            partial record Car
                : global::Mu.Composition.IRegistrar
            {
                public static void Register(global::Microsoft.Extensions.Configuration.IConfiguration configuration, global::SimpleInjector.Container container)
                {
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(configuration, message: "The source for configuration values must be provided.");
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(container, message: "The container must be provided.");

                    if (!global::Mu.Serialization.RuntimeTypeModelExtensions.HasBinding<global::MooVC.Testing.Mechanics.Car.Car>(global::ProtoBuf.Meta.RuntimeTypeModel.Default))
                    {
                        _ = global::Mu.Serialization.RuntimeTypeModelExtensions.BindOnce<global::MooVC.Testing.Mechanics.Car.Car>(global::ProtoBuf.Meta.RuntimeTypeModel.Default);
                    }

                    _ = global::Mu.Persistence.Composition.ContainerExtensions.RegisterWriteStore<global::MooVC.Testing.Mechanics.Car.Car, {{expectedIdentity}}>(
                        container,
                        configuration);
                }
            }
            """;

        var visitor = new GenerateRegistrarWhenUnitVisited();

        Unit car = TestData.Single.Car._Value
            .IdentifiedBy(identity is null ? Qualification.Unnamed : (Qualification)identity)
            .WithMetadata(metadata => metadata
                .IsPartial(true)
                .HasRegistrar(false));

        Model.Graph.Areas.Area.Units.Unit unit = new(TestData.Single.Units, 0, TestData.Single.Model, car);

        // Act
        IEnumerable<File> result = visitor.Observe(unit);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
    }

    [Test]
    public async Task GivenAPartialUnitWhenHasRegistrarThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateRegistrarWhenUnitVisited();
        Model model = TestData.Single.Model;

        Unit car = TestData.Single.Units._Value[0].WithMetadata(metadata => metadata
            .IsPartial(true)
            .HasRegistrar(true));

        Model.Graph.Areas.Area.Units.Unit unit = new(TestData.Single.Units, 0, model, car);

        // Act
        IEnumerable<File> result = visitor.Observe(unit);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GivenAUnitWhenHasRegistrarIsFalseThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateRegistrarWhenUnitVisited();
        Model model = TestData.Single.Model;

        Unit car = TestData.Single.Units._Value[0].WithMetadata(metadata => metadata
            .IsPartial(false)
            .HasRegistrar(false));

        Model.Graph.Areas.Area.Units.Unit unit = new(TestData.Single.Units, 0, model, car);

        // Act
        IEnumerable<File> result = visitor.Observe(unit);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GivenAUnitWhenOutOfScopeThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateRegistrarWhenUnitVisited();
        Model model = TestData.Single.Model;
        Model.Graph.Areas.Area.Units.Unit unit = new(TestData.Single.Units, 0, model, TestData.Single.Car._Value);

        // Act
        IEnumerable<File> result = visitor.Observe(unit);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }
}