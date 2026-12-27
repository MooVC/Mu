namespace Muify.Service.GenerateRegistrarWhenFeatureVisitedTests;

using Mu.Modelling;
using Mu.Modelling.Testing;
using Muify;

public sealed partial class WhenObserveIsCalled
{
    [Test]
    public async Task GivenAPartialFeatureWhenHasRegistrarIsFalseThenRegistrarDefinitionIsGenerated()
    {
        // Arrange
        const string expected = """
            namespace MooVC.Testing.Mechanics.Car.Register;

            using SimpleInjector;

            partial record Register
                : global::Mu.Composition.IRegistrar
            {
                public static void Register(global::Microsoft.Extensions.Configuration.IConfiguration configuration, global::SimpleInjector.Container container)
                {
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(configuration, message: "The source for configuration values must be provided.");
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(container, message: "The container must be provided.");

                    _ = global::Mu.Serialization.RuntimeTypeModelExtensions.BindOnce<global::MooVC.Testing.Mechanics.Car.Register.Register>(global::ProtoBuf.Meta.RuntimeTypeModel.Default);
                    _ = global::MooVC.Testing.Mechanics.Car.Register.ContainerExtensions.RegisterMode(container, configuration);
                }
            }
            """;

        var visitor = new GenerateRegistrarWhenFeatureVisited();
        Model model = TestData.Single.Model;

        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata
            .IsPartial(true)
            .HasRegistrar(false));

        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, model, register);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
        _ = await Assert.That(definition.Hint).IsEqualTo("MooVC.Testing.Mechanics.Car.Register.Register.Registrar");
    }

    [Test]
    [Arguments(false, true)]
    [Arguments(true, false)]
    public async Task GivenPayloadReferencesWhenBindersAreGeneratedOrExistingThenOnlyAvailableBindersAreApplied(bool hasBinder, bool isPartial)
    {
        // Arrange
        const string expected = """
            namespace MooVC.Testing.Mechanics.Car.Register;

            using SimpleInjector;

            partial record Register
                : global::Mu.Composition.IRegistrar
            {
                public static void Register(global::Microsoft.Extensions.Configuration.IConfiguration configuration, global::SimpleInjector.Container container)
                {
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(configuration, message: "The source for configuration values must be provided.");
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(container, message: "The container must be provided.");

                    if (!global::Mu.Serialization.RuntimeTypeModelExtensions.HasBinding<global::MooVC.Testing.Mechanics.Car.Register.Extras.Details>(global::ProtoBuf.Meta.RuntimeTypeModel.Default))
                    {
                        _ = global::Mu.Serialization.RuntimeTypeModelExtensions.BindOnce<global::MooVC.Testing.Mechanics.Car.Register.Extras.Details>(global::ProtoBuf.Meta.RuntimeTypeModel.Default);
                    }

                    _ = global::Mu.Serialization.RuntimeTypeModelExtensions.BindOnce<global::MooVC.Testing.Mechanics.Car.Register.Register>(global::ProtoBuf.Meta.RuntimeTypeModel.Default);
                    _ = global::MooVC.Testing.Mechanics.Car.Register.ContainerExtensions.RegisterMode(container, configuration);
                }
            }
            """;

        var visitor = new GenerateRegistrarWhenFeatureVisited();

        Poco details = Poco.Undefined
            .HasBinder(hasBinder)
            .IsPartial(isPartial)
            .WithAttributes(attribute => attribute.Named("Value").OfType(typeof(string)))
            .WithCharacteristics(characteristics => characteristics.IsRecord(true))
            .WithQualification((Name: "Details", Qualifier: "MooVC.Testing.Mechanics.Car.Register.Extras"));

        Poco unbound = Poco.Undefined
            .WithAttributes(attribute => attribute.Named("Value").OfType(typeof(string)))
            .WithCharacteristics(characteristics => characteristics.IsRecord(true))
            .WithQualification((Name: "Unbound", Qualifier: TestData.Single.Register.Namespace));

        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata
            .IsPartial(true)
            .HasRegistrar(false)
            .WithReferences(details)
            .WithReferences(unbound));

        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, TestData.Single.Model, register);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
    }

    [Test]
    public async Task GivenCustomRegistrarsThenBindingsAndRegistrarsAreAppliedBeforeModeRegistration()
    {
        // Arrange
        const string expected = """
            namespace MooVC.Testing.Mechanics.Car.Register;

            using SimpleInjector;

            partial record Register
                : global::Mu.Composition.IRegistrar
            {
                public static void Register(global::Microsoft.Extensions.Configuration.IConfiguration configuration, global::SimpleInjector.Container container)
                {
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(configuration, message: "The source for configuration values must be provided.");
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(container, message: "The container must be provided.");

                    _ = global::Mu.Serialization.RuntimeTypeModelExtensions.BindOnce<global::MooVC.Testing.Mechanics.Car.Register.Register>(global::ProtoBuf.Meta.RuntimeTypeModel.Default);

                    _ = global::Mu.Composition.ContainerExtensions.RegisterOnce<global::MooVC.Testing.Mechanics.Car.Register.CustomRegistrar>(
                        container,
                        configuration);

                    _ = global::MooVC.Testing.Mechanics.Car.Register.ContainerExtensions.RegisterMode(container, configuration);
                }
            }
            """;

        var visitor = new GenerateRegistrarWhenFeatureVisited();

        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata
            .IsPartial(true)
            .HasRegistrar(false)
            .WithRegistrars((Name: "CustomRegistrar", Qualifier: TestData.Single.Register.Namespace))
            .WithRegistrars((Name: "CustomRegistrar", Qualifier: TestData.Single.Register.Namespace)));

        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, TestData.Single.Model, register);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
    }

    [Test]
    public async Task GivenAPartialFeatureWhenHasRegistrarIsTrueThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateRegistrarWhenFeatureVisited();
        Model model = TestData.Single.Model;

        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata
            .IsPartial(true)
            .HasRegistrar(true));

        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, model, register);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GivenAFeatureWhenHasRegistrarIsFalseThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateRegistrarWhenFeatureVisited();
        Model model = TestData.Single.Model;

        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata
            .IsPartial(false)
            .HasRegistrar(false));

        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, model, register);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GivenAFeatureWhenOutOfScopeThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateRegistrarWhenFeatureVisited();
        Model model = TestData.Single.Model;
        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, model, TestData.Single.Register._Value);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }
}