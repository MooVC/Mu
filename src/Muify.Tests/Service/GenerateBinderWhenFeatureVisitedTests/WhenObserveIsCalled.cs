namespace Muify.Service.GenerateBinderWhenFeatureVisitedTests;

using Mu.Modelling;
using Mu.Modelling.Testing;
using Muify;

public sealed class WhenObserveIsCalled
{
    [Test]
    public async Task GivenAPartialRequestWhenHasBinderIsFalseThenBinderDefinitionIsGenerated()
    {
        // Arrange
        const string expectedHint = "MooVC.Testing.Mechanics.Car.Register.Register.Binder";

        string expected = """
            namespace MooVC.Testing.Mechanics.Car.Register;

            partial record Register
                : global::Mu.Serialization.IBinder
            {
                public static global::ProtoBuf.Meta.RuntimeTypeModel Bind(global::ProtoBuf.Meta.RuntimeTypeModel model)
                {
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(model, message: "The protobuf runtime model must be provided.");

                    var meta = model.Add(typeof(Register), false);

                    meta.UseConstructor = false;

                    meta.Add(1, "Identity");
                    meta.Add(2, "Proposed");
                    meta.Add(4, "Doors");
                    meta.Add(5, "Make");
                    meta.Add(6, "Model");

                    return model;
                }
            }
            """;

        var visitor = new GenerateBinderWhenFeatureVisited();

        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata
            .IsPartial(true)
            .HasBinder(false));

        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, TestData.Single.Model, register);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
        _ = await Assert.That(definition.Hint).IsEqualTo(expectedHint);
    }

    [Test]
    public async Task GivenATransitionalRequestThenItsTargetIsBoundAfterTheExistingPayloadTags()
    {
        // Arrange
        const string expected = """
            namespace MooVC.Testing.Mechanics.Car.Unregister;

            partial record Unregister
                : global::Mu.Serialization.IBinder
            {
                public static global::ProtoBuf.Meta.RuntimeTypeModel Bind(global::ProtoBuf.Meta.RuntimeTypeModel model)
                {
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(model, message: "The protobuf runtime model must be provided.");

                    var meta = model.Add(typeof(Unregister), false);

                    meta.UseConstructor = false;

                    meta.Add(1, "Identity");
                    meta.Add(2, "Proposed");
                    meta.Add(4, "Target");

                    return model;
                }
            }
            """;

        var visitor = new GenerateBinderWhenFeatureVisited();
        Feature unregister = TestData.Single.Unregister._Value.WithMetadata(metadata => metadata.IsPartial(true).HasBinder(false));
        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 2, TestData.Single.Model, unregister);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
    }

    [Test]
    public async Task GivenAPartialRequestWhenHasBinderThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateBinderWhenFeatureVisited();

        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata
            .IsPartial(true)
            .HasBinder(true));

        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, TestData.Single.Model, register);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GivenARequestWhenHasBinderIsFalseThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateBinderWhenFeatureVisited();

        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata
            .IsPartial(false)
            .HasBinder(false));

        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, TestData.Single.Model, register);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GivenAUnitWhenOutOfScopeThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateBinderWhenFeatureVisited();
        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = TestData.Single.Register;

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }
}