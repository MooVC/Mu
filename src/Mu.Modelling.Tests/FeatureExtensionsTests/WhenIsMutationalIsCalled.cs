namespace Mu.Modelling.FeatureExtensionsTests;

using MooVC.Syntax;

public sealed class WhenIsMutationalIsCalled
{
    private const string FeatureNameValue = "Feature";
    private const string RegisteredFactValue = "Registered";

    [Test]
    [Arguments("feature")]
    [Arguments("builder")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        Feature feature = missing == nameof(feature) ? default! : Feature.Undefined;
        Func<Mutational, Mutational> builder = missing == nameof(builder) ? default! : mutation => mutation.IsCreational();

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => feature.IsMutational(builder));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }

    [Test]
    public async Task GivenBuilderThenFeatureIsMutational()
    {
        // Arrange
        Feature original = Feature.Undefined.Named(new Name(FeatureNameValue));

        // Act
        Feature result = original.IsMutational(mutational => mutational
            .IsCreational()
            .Raises(new Name(RegisteredFactValue)));

        // Assert
        _ = await Assert.That(result.Type).IsEqualTo(Feature.Kinds.Mutational);
        _ = await Assert.That(result.Mutational.Fact).IsEqualTo(new Name(RegisteredFactValue));
        _ = await Assert.That(result.NonMutational).IsEqualTo(NonMutational.Undefined);
    }
}