namespace Muify.Service.GenerateTransformWhenFeatureVisitedTests;

using Mu.Modelling;
using Mu.Modelling.Testing;
using Muify;

public sealed class WhenObserveIsCalled
{
    [Test]
    public async Task GivenMutationalFeaturesInDifferentNamespacesThenTheirTransformsHaveDistinctHints()
    {
        // Arrange
        string[] expectedHints =
        [
            "MooVC.Testing.Mechanics.Car.Register.Transform",
            "MooVC.Testing.Mechanics.Car.Unregister.Transform",
        ];

        var visitor = new GenerateTransformWhenFeatureVisited();
        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata.HasFact(false));
        Feature unregister = TestData.Single.Unregister._Value.WithMetadata(metadata => metadata.HasFact(false));
        Model.Graph.Areas.Area.Units.Unit.Features.Feature registerFeature = new(TestData.Single.Features, 1, TestData.Single.Model, register);
        Model.Graph.Areas.Area.Units.Unit.Features.Feature unregisterFeature = new(TestData.Single.Features, 2, TestData.Single.Model, unregister);

        // Act
        string[] hints = visitor
            .Observe(registerFeature)
            .Concat(visitor.Observe(unregisterFeature))
            .Select(file => file.Hint)
            .ToArray();

        // Assert
        _ = await Assert.That(hints).IsEquivalentTo(expectedHints);
        _ = await Assert.That(hints.Distinct().Count()).IsEqualTo(hints.Length);
    }

    [Test]
    public async Task GivenAMutationalFeatureWhenQualificationsAreEmptyThenTransformDefinitionIsGenerated()
    {
        // Arrange
        const string expected = """
            namespace MooVC.Testing.Mechanics.Car.Register;

            using MooVC.Testing.Mechanics.Car;

            internal sealed class Transform
                : global::Mu.Modelling.Services.ITransform<global::MooVC.Testing.Mechanics.Car.Car, global::MooVC.Testing.Mechanics.Car.Register.Registered>
            {
                public global::MooVC.Testing.Mechanics.Car.Car Apply(
                    global::MooVC.Testing.Mechanics.Car.Car aggregate,
                    global::MooVC.Testing.Mechanics.Car.Register.Registered fact)
                {
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(aggregate, message: "The aggregate to update must be provided.");
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(fact, message: "The fact to apply must be provided.");

                    return aggregate with
                    {
                        Doors = fact.Doors,
                        Make = fact.Make,
                        Model = fact.Model,
                    };
                }
            }
            """;

        var visitor = new GenerateTransformWhenFeatureVisited();
        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata.HasFact(false));
        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, TestData.Single.Model, register);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
        _ = await Assert.That(definition.Hint).IsEqualTo("MooVC.Testing.Mechanics.Car.Register.Transform");
    }

    [Test]
    public async Task GivenAMutationalFeatureWhenQualificationsExistThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateTransformWhenFeatureVisited();

        Feature register = TestData.Single.Register._Value.WithMetadata(metadata => metadata
            .HasFact(false)
            .WithTransforms("MooVC.Testing.Transform"));

        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 1, TestData.Single.Model, register);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GivenANonMutationalFeatureWhenQualificationsAreEmptyThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateTransformWhenFeatureVisited();
        Feature findCarsBy = TestData.Single.FindCarsBy._Value.WithMetadata(metadata => metadata.HasFact(false));
        Model.Graph.Areas.Area.Units.Unit.Features.Feature feature = new(TestData.Single.Features, 0, TestData.Single.Model, findCarsBy);

        // Act
        IEnumerable<File> result = visitor.Observe(feature);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GivenAFeatureWhenOutOfScopeThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateTransformWhenFeatureVisited();

        // Act
        IEnumerable<File> result = visitor.Observe(TestData.Single.Register);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }
}