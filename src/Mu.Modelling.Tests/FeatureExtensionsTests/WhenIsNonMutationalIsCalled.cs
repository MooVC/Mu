namespace Mu.Modelling.FeatureExtensionsTests;

using MooVC.Syntax;

public sealed class WhenIsNonMutationalIsCalled
{
    private const string FeatureNameValue = "Feature";
    private const string ViewNameValue = "View";

    [Test]
    [Arguments("feature")]
    [Arguments("builder")]
    public async Task GivenMissingArgumentWithBuilderThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Feature feature = missing == nameof(feature) ? default! : Feature.Undefined;
        Func<NonMutational, NonMutational> builder = missing == nameof(builder) ? default! : query => query.FromReadStore();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => feature.IsNonMutational(builder));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenNullFeatureThenIdentifiesTheArgument()
    {
        // Arrange
        Feature feature = default!;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => feature.IsNonMutational());

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(nameof(feature));
    }

    [Test]
    public async Task GivenBuilderThenFeatureIsNonMutational()
    {
        // Arrange
        Feature original = Feature.Undefined.Named(FeatureNameValue);

        // Act
        Feature result = original.IsNonMutational(nonMutational => nonMutational
            .FromWriteStore()
            .Using(view => view.Named(ViewNameValue)));

        // Assert
        _ = await Assert.That(result.Type).IsEqualTo(Feature.Kinds.NonMutational);
        _ = await Assert.That(result.NonMutational.View.Name).IsEqualTo(new Name(ViewNameValue));
        _ = await Assert.That(result.Mutational).IsEqualTo(Mutational.Undefined);
    }
}