namespace Mu.Modelling.Components.SolutionTests;

using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Microsoft.Extensions.DependencyInjection;
using MooVC.Modelling;
using AreaGraph = Mu.Modelling.Model.Graph.Areas.Area;
using DomainProject = Mu.Modelling.Components.Domain.Project;
using FeatureGraph = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit.Features.Feature;
using FeatureProject = Mu.Modelling.Components.Feature.Project;
using UnitGraph = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit;

public sealed class WhenObserveIsCalled
{
    private const string AreaName = "Mechanics";

    private const string CompanyName = "MooVC";

    private const string FeatureName = "Register";

    private const string ModelName = "Testing";

    private const string UnitName = "Car";

    [Test]
    [Arguments("", "MooVC.Testing")]
    [Arguments("Extra.One", "MooVC.Testing.Extra.One")]
    public async Task GivenAModelScopeThenItsSolutionIncludesItsAreaUnitAndFeatureProjects(string scope, string solutionName)
    {
        // Arrange
        var visitor = new Solution();
        Model model = CreateModel().ScopedWithin(scope);
        string areaProject = $"{solutionName}.{AreaName}";
        string unitProject = $"{areaProject}.{UnitName}";
        string featureProject = $"{unitProject}.{FeatureName}";

        string content = $$"""
            <Solution>
              <Folder Name="/src/">
                <Project Path="src/{{areaProject}}/{{areaProject}}.csproj" />
                <Project Path="src/{{unitProject}}/{{unitProject}}.csproj" />
                <Project Path="src/{{featureProject}}/{{featureProject}}.csproj" />
              </Folder>
            </Solution>
            """;

        var expected = new File(content, "slnx", solutionName, string.Empty);

        // Act
        IAsyncEnumerable<File> result = Observe(visitor, model, CancellationToken.None);

        // Assert
        _ = await Assert.That(result).HasCount(1);
        File actual = await result.FirstAsync();
        _ = await Assert.That(actual).IsEqualTo(expected);
    }

    [Test]
    public async Task GivenUnorderedAndRepeatedProjectsThenTheSolutionHasDistinctProjectsInNameOrder()
    {
        // Arrange
        var visitor = new Solution();

        const string content = """
            <Solution>
              <Folder Name="/src/">
                <Project Path="src/MooVC.Testing.Alpha/MooVC.Testing.Alpha.csproj" />
                <Project Path="src/MooVC.Testing.Alpha.Bike/MooVC.Testing.Alpha.Bike.csproj" />
                <Project Path="src/MooVC.Testing.Alpha.Car/MooVC.Testing.Alpha.Car.csproj" />
                <Project Path="src/MooVC.Testing.Alpha.Car.Close/MooVC.Testing.Alpha.Car.Close.csproj" />
                <Project Path="src/MooVC.Testing.Alpha.Car.Open/MooVC.Testing.Alpha.Car.Open.csproj" />
                <Project Path="src/MooVC.Testing.Zeta/MooVC.Testing.Zeta.csproj" />
                <Project Path="src/MooVC.Testing.Zeta.Train/MooVC.Testing.Zeta.Train.csproj" />
              </Folder>
            </Solution>
            """;

        var expected = new File(content, "slnx", "MooVC.Testing", string.Empty);

        Model model = Model.Undefined
            .For(CompanyName)
            .Named(ModelName)
            .Defines(area => area
                .Named("Zeta")
                .ResponsibleFor(unit => unit.Named("Train")))
            .Defines(area => area
                .Named("Alpha")
                .ResponsibleFor(unit => unit
                    .Named(UnitName)
                    .Featuring(feature => feature.Named("Open").IsNonMutational())
                    .Featuring(feature => feature.Named("Close").IsNonMutational())
                    .Featuring(feature => feature.Named("Open").IsNonMutational()))
                .ResponsibleFor(unit => unit.Named("Bike")))
            .Defines(area => area.Named("Alpha"));

        // Act
        File actual = await Observe(visitor, model, CancellationToken.None).FirstAsync();

        // Assert
        _ = await Assert.That(actual).IsEqualTo(expected);
    }

    [Test]
    public async Task GivenAnAreaWithoutUnitsOrComponentsThenItsGeneratedProjectIsIncluded()
    {
        // Arrange
        var visitor = new Solution();

        const string content = """
            <Solution>
              <Folder Name="/src/">
                <Project Path="src/MooVC.Testing.Mechanics/MooVC.Testing.Mechanics.csproj" />
              </Folder>
            </Solution>
            """;

        var expected = new File(content, "slnx", "MooVC.Testing", string.Empty);

        Model model = Model.Undefined
            .For(CompanyName)
            .Named(ModelName)
            .Defines(area => area.Named(AreaName));

        // Act
        File actual = await Observe(visitor, model, CancellationToken.None).FirstAsync();

        // Assert
        _ = await Assert.That(actual).IsEqualTo(expected);
    }

    [Test]
    public async Task GivenANamedModelWithoutProjectsThenAnEmptySolutionIsReturned()
    {
        // Arrange
        var visitor = new Solution();

        const string content = """
            <Solution />
            """;

        var expected = new File(content, "slnx", "MooVC.Testing", string.Empty);
        Model model = Model.Undefined.For(CompanyName).Named(ModelName);

        // Act
        File actual = await Observe(visitor, model, CancellationToken.None).FirstAsync();

        // Assert
        _ = await Assert.That(actual).IsEqualTo(expected);
    }

    [Test]
    public async Task GivenAnUndefinedModelThenNothingIsReturned()
    {
        // Arrange
        var visitor = new Solution();

        // Act
        File[] result = await Observe(visitor, Model.Undefined, CancellationToken.None).ToArrayAsync();

        // Assert
        _ = await Assert.That(result).IsEmpty();
    }

    [Test]
    public async Task GivenCancelledGenerationThenTheOriginalCancellationIsObserved()
    {
        // Arrange
        var visitor = new Solution();
        Model model = CreateModel();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        // Act
        OperationCanceledException? exception = default;

        try
        {
            _ = await Observe(visitor, model, cancellation.Token).ToArrayAsync();
        }
        catch (OperationCanceledException failure)
        {
            exception = failure;
        }

        // Assert
        _ = await Assert.That(exception).IsNotNull();
        _ = await Assert.That(exception!.CancellationToken).IsEqualTo(cancellation.Token);
    }

    [Test]
    public async Task GivenRegisteredVisitorsWhenTheModelIsNavigatedThenOneSolutionIncludesEveryGeneratedProject()
    {
        // Arrange
        const int expectedProjectCount = 3;
        Model model = CreateModel();
        var solution = new Solution();
        var domain = new DomainProject();
        var feature = new FeatureProject();
        var services = new ServiceCollection();
        _ = services.AddSingleton<IModelVisitor<Model.Graph.Areas, File>>(solution);
        _ = services.AddSingleton<IModelVisitor<AreaGraph, File>>(domain);
        _ = services.AddSingleton<IModelVisitor<UnitGraph, File>>(domain);
        _ = services.AddSingleton<IModelVisitor<FeatureGraph, File>>(feature);
        _ = services.AddModelNavigator();
        using ServiceProvider provider = services.BuildServiceProvider();
        IModelNavigator navigator = provider.GetRequiredService<IModelNavigator>();

        // Act
        File[] result = await navigator.Navigate<File>(model, CancellationToken.None).ToArrayAsync();

        // Assert
        File actual = await Assert.That(result.Where(file => file.Extension == "slnx")).HasSingleItem();

        string[] projectPaths = result
            .Where(file => file.Extension == "csproj")
            .Select(file => file.FullPath.Replace('\\', '/'))
            .ToArray();

        string[] includedProjects = XDocument.Parse(actual.Content)
            .Descendants("Project")
            .Select(project => project.Attribute("Path")!.Value)
            .ToArray();

        _ = await Assert.That(projectPaths.Length).IsEqualTo(expectedProjectCount);
        _ = await Assert.That(includedProjects).IsEquivalentTo(projectPaths);
    }

    private static Model CreateModel()
    {
        return Model.Undefined
            .For(CompanyName)
            .Named(ModelName)
            .Defines(area => area
                .Named(AreaName)
                .ResponsibleFor(unit => unit
                    .Named(UnitName)
                    .Featuring(feature => feature.Named(FeatureName).IsNonMutational())));
    }

    private static async IAsyncEnumerable<File> Observe(
        Solution visitor,
        Model model,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var services = new ServiceCollection();
        _ = services.AddSingleton<IModelVisitor<Model.Graph.Areas, File>>(visitor);
        _ = services.AddModelNavigator();
        using ServiceProvider provider = services.BuildServiceProvider();
        IModelNavigator navigator = provider.GetRequiredService<IModelNavigator>();

        await foreach (File file in navigator.Navigate<File>(model, cancellationToken).ConfigureAwait(false))
        {
            yield return file;
        }
    }
}