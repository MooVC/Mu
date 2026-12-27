namespace Muify.Domain.GenerateBinderWhenUnitVisitedTests;

using Mu.Modelling;
using Mu.Modelling.Testing;
using Muify;

public sealed class WhenObserveIsCalled
{
    [Test]
    public async Task GivenAPartialUnitWhenHasBinderIsFalseThenBinderDefinitionIsGenerated()
    {
        // Arrange
        string expected = """
            namespace MooVC.Testing.Mechanics.Car;

            partial record Car
                : global::Mu.Serialization.IBinder
            {
                public static global::ProtoBuf.Meta.RuntimeTypeModel Bind(global::ProtoBuf.Meta.RuntimeTypeModel model)
                {
                    _ = global::Light.GuardClauses.Check.MustNotBeNull(model, message: "The protobuf runtime model must be provided.");

                    var meta = model.Add(typeof(Car), false);

                    meta.UseConstructor = false;

                    meta.Add(1, "Propositions");
                    meta.Add(2, "Revision");
                    meta.Add(3, "Doors");
                    meta.Add(4, "Make");
                    meta.Add(5, "Model");
                    meta.Add(6, "Wheels");

                    return model;
                }
            }
            """;

        var visitor = new GenerateBinderWhenUnitVisited();
        Model model = TestData.Single.Model;

        Unit car = TestData.Single.Units._Value[0].WithMetadata(metadata => metadata
            .IsPartial(true)
            .HasBinder(false));

        Model.Graph.Areas.Area.Units.Unit unit = new(TestData.Single.Units, 0, model, car);

        // Act
        IEnumerable<File> result = visitor.Observe(unit);

        // Assert
        File definition = await Assert.That(result).HasSingleItem();
        _ = await Assert.That(definition.Content).IsEqualTo(expected);
        _ = await Assert.That(definition.Hint).IsEqualTo("MooVC.Testing.Mechanics.Car.Car.Binder");
    }

    [Test]
    public async Task GivenAPartialUnitWhenHasBinderThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateBinderWhenUnitVisited();
        Model model = TestData.Single.Model;

        Unit car = TestData.Single.Units._Value[0].WithMetadata(metadata => metadata
            .IsPartial(true)
            .HasBinder(true));

        Model.Graph.Areas.Area.Units.Unit unit = new(TestData.Single.Units, 0, model, car);

        // Act
        IEnumerable<File> result = visitor.Observe(unit);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GivenAUnitWhenHasBinderIsFalseThenNothingIsGenerated()
    {
        // Arrange
        var visitor = new GenerateBinderWhenUnitVisited();
        Model model = TestData.Single.Model;

        Unit car = TestData.Single.Units._Value[0].WithMetadata(metadata => metadata
            .IsPartial(false)
            .HasBinder(false));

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
        var visitor = new GenerateBinderWhenUnitVisited();
        Model model = TestData.Single.Model;
        Model.Graph.Areas.Area.Units.Unit unit = new(TestData.Single.Units, 0, model, TestData.Single.Car._Value);

        // Act
        IEnumerable<File> result = visitor.Observe(unit);

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }
}