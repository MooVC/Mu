namespace Muify.ModelGeneratorTests.CollectionVisitorTests;

using Mu.Modelling;

public sealed class WhenObserveIsCalled
{
    [Test]
    public async Task GivenMissingInstanceThenIdentifiesTheArgument()
    {
        // Arrange
        var provider = new ModelGenerator.ServiceProvider();
        var visitors = (IEnumerable<IModelVisitor<Model.Graph.Metadata, File>>)provider.GetService(typeof(IEnumerable<IModelVisitor<Model.Graph.Metadata, File>>));
        IModelVisitor<Model.Graph.Metadata, File> visitor = visitors.Single();
        Model.Graph.Metadata instance = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = visitor.Observe(instance).ToArray());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(instance));
    }
}