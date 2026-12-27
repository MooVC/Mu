namespace Mu.Modelling.Components.Feature.ResultTests;

using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using MooVC.Modelling;
using MooVC.Syntax.CSharp;
using Mu.Modelling.Testing;
using Result = Mu.Modelling.Components.Feature.Result;

public sealed class WhenObserveIsCalled
{
    [Test]
    public async Task GivenACreationWithoutExplicitResultsThenTheDefaultIdentityResultIsPreserved()
    {
        // Arrange
        var visitor = new Result();

        // Act
        IAsyncEnumerable<File> results = visitor.Observe(TestData.Single.Register, CancellationToken.None);

        // Assert
        _ = await Assert.That(results).IsEmpty();
    }

    [Test]
    public async Task GivenAFeatureWhenNonMutationalThenNonMutationalDefinitionIsReturned()
    {
        // Arrange
        var visitor = new Result();

        const string content = """
            namespace MooVC.Testing.Mechanics.Car.FindCarsBy;

            using System.Collections.Immutable;
            using MooVC.Testing.Mechanics.Car;

            public sealed partial record FindCarsBy
            {
                public sealed partial record Result(ImmutableArray<Car> Cars)
                {
                    public ImmutableArray<Car> Cars { get; init; }
                     = global::Light.GuardClauses.Check.MustNotBeNullReference(Cars, message: "The Cars argument must be provided.");
                }
            }
            """;

        var expected = new File(content, "cs", "FindCarsBy.Result", "src/MooVC.Testing.Mechanics.Car.FindCarsBy/");

        // Act
        IAsyncEnumerable<File> results = visitor.Observe(TestData.Single.FindCarsBy, CancellationToken.None);

        // Assert
        _ = await Assert.That(results).HasCount(1);
        File item = await results.FirstAsync();
        _ = await Assert.That(item).IsEqualTo(expected);
    }

    [Test]
    public async Task GivenRequiredAndNullableResultsThenOnlyTheRequiredResultIsGuarded()
    {
        // Arrange
        Model model = Model.Undefined
            .For("MooVC")
            .Named("Testing")
            .Defines(area => area
                .Named("Mechanics")
                .ResponsibleFor(unit => unit
                    .Named("Car")
                    .Featuring(feature => feature
                        .Named("Find")
                        .IsNonMutational()
                        .Returning(result => result.Named("Make").OfType(typeof(string)))
                        .Returning(result => result.Named("Model").OfType(typeof(string), type => type.IsNullable(true))))));

        var services = new ServiceCollection();
        _ = services.AddMuComponents();
        using ServiceProvider provider = services.BuildServiceProvider();
        IModelNavigator navigator = provider.GetRequiredService<IModelNavigator>();

        // Act
        File[] files = await navigator.Navigate<File>(model, CancellationToken.None).ToArrayAsync();

        // Assert
        File result = await Assert.That(files.Where(file => file.Name == "Find.Result")).HasSingleItem();
        _ = await Assert.That(result.Content).Contains("public string Make { get; init; }");
        _ = await Assert.That(result.Content).Contains("global::Light.GuardClauses.Check.MustNotBeNullReference(Make, message: \"The Make argument must be provided.\");");
        _ = await Assert.That(result.Content).Contains("string? Model");
        _ = await Assert.That(result.Content).DoesNotContain("MustNotBeNullReference(Model");
    }

    [Test]
    public async Task GivenAFeatureWhenTransitionalThenTransitionalDefinitionIsReturned()
    {
        // Arrange
        var visitor = new Result();

        // Act
        IAsyncEnumerable<File> results = visitor.Observe(TestData.Single.Unregister, CancellationToken.None);

        // Assert
        _ = await Assert.That(results).IsEmpty();
    }
}