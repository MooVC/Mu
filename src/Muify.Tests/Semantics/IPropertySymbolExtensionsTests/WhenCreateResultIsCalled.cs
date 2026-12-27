namespace Muify.Semantics.IPropertySymbolExtensionsTests;

using Microsoft.CodeAnalysis;
using Mu.Modelling;

public sealed class WhenCreateResultIsCalled
{
    [Test]
    [Arguments("result")]
    [Arguments("feature")]
    public async Task GivenMissingArgumentThenIdentifiesTheArgument(string missing)
    {
        // Arrange
        IPropertySymbol result = missing == nameof(result) ? default! : Substitute.For<IPropertySymbol>();
        Feature feature = missing == nameof(feature) ? default! : Feature.Undefined;

        // Act
        ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => _ = result.CreateResult(feature));

        // Assert
        _ = await Assert.That(error.ParamName).IsEqualTo(missing);
    }
}