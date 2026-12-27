namespace Muify.ModelGeneratorTests.CollectionVisitorTests;

using System.Reflection;
using Light.GuardClauses.Exceptions;
using Mu.Modelling;

public sealed class WhenConstructorIsCalled
{
    [Test]
    [Arguments(false, typeof(ArgumentNullException))]
    [Arguments(true, typeof(ExistingItemException))]
    public async Task GivenMissingVisitorsOrNullElementThenIdentifiesTheArgument(bool hasCollection, Type expected)
    {
        // Arrange
        var provider = new ModelGenerator.ServiceProvider();
        var visitors = (IEnumerable<IModelVisitor<Model.Graph.Metadata, File>>)provider.GetService(typeof(IEnumerable<IModelVisitor<Model.Graph.Metadata, File>>));
        ConstructorInfo constructor = visitors.Single().GetType().GetConstructors().Single();
        Type[]? invalid = hasCollection ? [default!] : null;

        // Act
        TargetInvocationException failure = Assert.Throws<TargetInvocationException>(() => _ = constructor.Invoke([invalid]));

        // Assert
        _ = await Assert.That(failure.InnerException!.GetType()).IsEqualTo(expected);
        _ = await Assert.That(((ArgumentException)failure.InnerException).ParamName).IsEqualTo(nameof(visitors));
    }
}