namespace Muify.Modelling.FeatureExtensionsTests;

using Feature = Mu.Modelling.Model.Graph.Areas.Area.Units.Unit.Features.Feature;

public sealed class WhenGetResultSymbolIsCalled
{
    [Test]
    public async Task GivenMissingFeatureThenIdentifiesTheArgument()
    {
        // Arrange
        Feature feature = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = feature.GetResultSymbol());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(feature));
    }
}