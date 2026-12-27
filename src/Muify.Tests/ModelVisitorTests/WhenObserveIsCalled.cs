namespace Muify.ModelVisitorTests;

using Mu.Modelling;
using AreaComponent = Mu.Modelling.Model.Graph.Areas.Area.Components.Component;
using Feature = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit.Features.Feature;
using FeatureReference = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit.Features.Feature.Metadata.References.Poco;
using Metadata = Mu.Modelling.Model.Graph.Metadata;
using Unit = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit;
using UnitComponent = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit.Components.Component;
using UnitIdentity = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit.Identity;

public sealed class WhenObserveIsCalled
{
    public static IEnumerable<Type> AreaComponentVisitors()
    {
        return VisitorsFor(typeof(IModelVisitor<AreaComponent, File>));
    }

    public static IEnumerable<Type> UnitComponentVisitors()
    {
        return VisitorsFor(typeof(IModelVisitor<UnitComponent, File>));
    }

    public static IEnumerable<Type> FeatureVisitors()
    {
        return VisitorsFor(typeof(IModelVisitor<Feature, File>));
    }

    public static IEnumerable<Type> FeatureReferenceVisitors()
    {
        return VisitorsFor(typeof(IModelVisitor<FeatureReference, File>));
    }

    public static IEnumerable<Type> MetadataVisitors()
    {
        return VisitorsFor(typeof(IModelVisitor<Metadata, File>));
    }

    public static IEnumerable<Type> UnitVisitors()
    {
        return VisitorsFor(typeof(IModelVisitor<Unit, File>));
    }

    public static IEnumerable<Type> UnitIdentityVisitors()
    {
        return VisitorsFor(typeof(IModelVisitor<UnitIdentity, File>));
    }

    [Test]
    [MethodDataSource(nameof(AreaComponentVisitors))]
    public async Task GivenMissingAreaComponentThenIdentifiesTheArgument(Type visitorType)
    {
        // Arrange
        var visitor = (IModelVisitor<AreaComponent, File>)Activator.CreateInstance(visitorType)!;
        AreaComponent component = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = visitor.Observe(component).ToArray());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(component));
    }

    [Test]
    [MethodDataSource(nameof(UnitComponentVisitors))]
    public async Task GivenMissingUnitComponentThenIdentifiesTheArgument(Type visitorType)
    {
        // Arrange
        var visitor = (IModelVisitor<UnitComponent, File>)Activator.CreateInstance(visitorType)!;
        UnitComponent component = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = visitor.Observe(component).ToArray());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(component));
    }

    [Test]
    [MethodDataSource(nameof(FeatureVisitors))]
    public async Task GivenMissingFeatureThenIdentifiesTheArgument(Type visitorType)
    {
        // Arrange
        var visitor = (IModelVisitor<Feature, File>)Activator.CreateInstance(visitorType)!;
        Feature feature = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = visitor.Observe(feature).ToArray());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(feature));
    }

    [Test]
    [MethodDataSource(nameof(FeatureReferenceVisitors))]
    public async Task GivenMissingFeatureReferenceThenIdentifiesTheArgument(Type visitorType)
    {
        // Arrange
        var visitor = (IModelVisitor<FeatureReference, File>)Activator.CreateInstance(visitorType)!;
        FeatureReference poco = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = visitor.Observe(poco).ToArray());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(poco));
    }

    [Test]
    [MethodDataSource(nameof(MetadataVisitors))]
    public async Task GivenMissingMetadataThenIdentifiesTheArgument(Type visitorType)
    {
        // Arrange
        var visitor = (IModelVisitor<Metadata, File>)Activator.CreateInstance(visitorType)!;
        Metadata metadata = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = visitor.Observe(metadata).ToArray());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(metadata));
    }

    [Test]
    [MethodDataSource(nameof(UnitVisitors))]
    public async Task GivenMissingUnitThenIdentifiesTheArgument(Type visitorType)
    {
        // Arrange
        var visitor = (IModelVisitor<Unit, File>)Activator.CreateInstance(visitorType)!;
        Unit unit = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = visitor.Observe(unit).ToArray());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(unit));
    }

    [Test]
    [MethodDataSource(nameof(UnitIdentityVisitors))]
    public async Task GivenMissingUnitIdentityThenIdentifiesTheArgument(Type visitorType)
    {
        // Arrange
        var visitor = (IModelVisitor<UnitIdentity, File>)Activator.CreateInstance(visitorType)!;
        UnitIdentity identity = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = visitor.Observe(identity).ToArray());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(identity));
    }

    private static IEnumerable<Type> VisitorsFor(Type contract)
    {
        return typeof(ModelGenerator).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && !type.ContainsGenericParameters && contract.IsAssignableFrom(type));
    }
}